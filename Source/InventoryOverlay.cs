using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SpeedRave
{
    public class InventoryOverlay : MonoBehaviour
    {
        // The font the game's own inventory counter uses, so every overlay matches the HUD
        private static Font gameFont;
        public static Font GameFont
        {
            get
            {
                if (gameFont != null) return gameFont;
                SuperTextMesh stm = ReferenceManager.ActiveFoodControl?.inventoryText;
                if (stm != null) gameFont = stm.font != null ? stm.font : stm.data.defaultFont; // STM falls back to its data asset's font when none is set
                return gameFont;
            }
        }

        // References
        private GameObject inventoryGO;
        private FoodControl foodControl;

        // Textures
        private Texture2D cheeseTexture; 
        private Texture2D fruitTexture;

        // Data Structures
        private class ItemDef
        {
            public string boolFieldName;
            public string objectFieldName;
            public FieldInfo boolField;
            public FieldInfo objectField;

            public Texture texture;
            public Rect uvRect;
            public bool isCollected;
        }

        private readonly List<ItemDef> allItems = new List<ItemDef>();
        private readonly List<Texture> displayList = new List<Texture>();
        private readonly List<Rect> displayUVs = new List<Rect>();

        // Styles
        private GUIStyle textStyle;
        private GUIStyle shadowStyle;
        private bool initialized = false;

        private void Awake()
        {
            textStyle = new GUIStyle();
            textStyle.normal.textColor = Color.white;
            textStyle.fontSize = (int)Plugin.TextHeight.Value;
            textStyle.alignment = TextAnchor.MiddleLeft;
            textStyle.richText = true;

            shadowStyle = new GUIStyle();
            shadowStyle.normal.textColor = Color.black;
            shadowStyle.fontSize = (int)Plugin.TextHeight.Value;
            shadowStyle.alignment = TextAnchor.MiddleLeft;
            shadowStyle.richText = true;

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (cheeseTexture != null) Destroy(cheeseTexture);
            if (fruitTexture != null) Destroy(fruitTexture);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            initialized = false;
            inventoryGO = null;
            foodControl = null;
        }

        private void Start()
        {
            AddItemDef("haveKey", "key");
            AddItemDef("hasDuck", "ducky");
            AddItemDef("hasPizza", "pizza");
            AddItemDef("hasMug", "mug");
            AddItemDef("hasPyramid", "pyramid");
            AddItemDef("hasBottlecap", "bottlecap");
        }

        private void AddItemDef(string boolField, string objField)
        {
            allItems.Add(new ItemDef
            {
                boolFieldName = boolField,
                objectFieldName = objField,
                boolField = typeof(FoodControl).GetField(boolField),
                objectField = typeof(FoodControl).GetField(objField)
            });
        }

        private void Update()
        {
            if (!initialized || inventoryGO == null)
            {
                AttemptInit();
            }

            if (initialized)
            {
                CheckInventoryState();
            }
        }

        private void LoadLocalTextures()
        {
            if (cheeseTexture == null) cheeseTexture = LoadTextureFromFile("cheese.png");
            if (fruitTexture == null) fruitTexture = LoadTextureFromFile("fruit.png");
        }

        // Icons ship inside the DLL; a file in BepInEx/CustomTextures with the same name overrides it.
        private Texture2D LoadTextureFromFile(string filename)
        {
            try
            {
                string overridePath = Path.Combine(Paths.BepInExRootPath, "CustomTextures", filename);
                byte[] fileData;
                if (File.Exists(overridePath))
                {
                    fileData = File.ReadAllBytes(overridePath);
                }
                else
                {
                    using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(filename))
                    {
                        if (s == null) return null;
                        fileData = new byte[s.Length];
                        s.Read(fileData, 0, fileData.Length);
                    }
                }

                Texture2D tex = new Texture2D(2, 2);
                if (tex.LoadImage(fileData))
                {
                    tex.name = filename;
                    tex.filterMode = FilterMode.Bilinear;
                    return tex;
                }
                Destroy(tex);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SpeedRave] Failed to load texture {filename}: {e.Message}");
            }
            return null;
        }

        private void AttemptInit()
        {
            inventoryGO = ReferenceManager.ActiveInventory;

            if (inventoryGO != null)
            {
                foodControl = ReferenceManager.ActiveFoodControl;

                LoadLocalTextures();

                // Find Item Textures using cached FieldInfo
                foreach (var item in allItems)
                {
                    if (item.texture != null) continue;

                    if (item.objectField != null)
                    {
                        GameObject itemGO = item.objectField.GetValue(foodControl) as GameObject;
                        if (itemGO != null)
                        {
                            ExtractTextureInfo(itemGO, item);
                        }
                    }
                }
                initialized = true;
            }
        }

        private void ExtractTextureInfo(GameObject go, ItemDef item)
        {
            Sprite sprite = null;

            var img = go.GetComponent<Image>();
            if (img != null) sprite = img.sprite;

            if (sprite == null)
            {
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr != null) sprite = sr.sprite;
            }

            if (sprite == null)
            {
                var childImg = go.GetComponentInChildren<Image>();
                if (childImg != null) sprite = childImg.sprite;
            }

            if (sprite != null)
            {
                item.texture = sprite.texture;
                Rect r = sprite.textureRect;
                float w = sprite.texture.width;
                float h = sprite.texture.height;
                item.uvRect = new Rect(r.x / w, r.y / h, r.width / w, r.height / h);
            }
            else
            {
                item.uvRect = new Rect(0, 0, 1, 1);
            }
        }

        private void CheckInventoryState()
        {
            if (foodControl == null) return;

            foreach (var item in allItems)
            {
                if (item.boolField != null)
                {
                    bool hasItem = (bool)item.boolField.GetValue(foodControl);

                    if (hasItem && !item.isCollected)
                    {
                        item.isCollected = true;
                        if (item.texture != null)
                        {
                            displayList.Add(item.texture);
                            displayUVs.Add(item.uvRect);
                        }
                    }
                    else if (!hasItem && item.isCollected)
                    {
                        item.isCollected = false;
                        if (item.texture != null)
                        {
                            int index = displayList.IndexOf(item.texture);
                            if (index != -1)
                            {
                                displayList.RemoveAt(index);
                                displayUVs.RemoveAt(index);
                            }
                        }
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (!Plugin.InventoryOverlayEnabled.Value || !initialized || foodControl == null || foodControl.display || textStyle == null) return;

            textStyle.font = shadowStyle.font = GameFont;
            int targetFontSize = (int)Plugin.TextHeight.Value;
            textStyle.fontSize = targetFontSize;
            shadowStyle.fontSize = targetFontSize;

            float startX = 10f;
            float currentY = Screen.height - Plugin.IconSize.Value;

            bool canShowLogos = Plugin.UseIcons.Value && cheeseTexture != null && fruitTexture != null;

            if (canShowLogos)
            {
                // Draw Fruit (Bottom row)
                DrawRow(startX, currentY, fruitTexture, new Rect(0, 0, 1, 1), foodControl.fruit.ToString());

                // Move Y up for the Cheese row
                currentY -= (Plugin.IconSize.Value + Plugin.Padding.Value);

                DrawRow(startX, currentY, cheeseTexture, new Rect(0, 0, 1, 1), foodControl.cheese.ToString());

                currentY -= (Plugin.IconSize.Value + Plugin.Padding.Value);
            }
            else
            {
                // Text-only fallback
                string txt = $"Cheese: {foodControl.cheese}    Fruit: {foodControl.fruit}";
                DrawTextWithShadow(startX, currentY, txt);
                currentY -= Plugin.TextHeight.Value + Plugin.Padding.Value;
            }

            float itemX = startX;
            for (int i = 0; i < displayList.Count; i++)
            {
                Texture tex = displayList[i];
                Rect uv = displayUVs[i];

                if (tex != null)
                {
                    DrawIconWithShadow(itemX, currentY, Plugin.IconSize.Value, tex, uv);

                    if (Plugin.VerticalIcons.Value)
                    {
                        currentY -= (Plugin.IconSize.Value + Plugin.Padding.Value);
                    }
                    else
                    {
                        itemX += (Plugin.IconSize.Value + Plugin.Padding.Value);
                    }
                }
            }
        }

        private void DrawRow(float x, float y, Texture icon, Rect uv, string countText)
        {
            DrawIconWithShadow(x, y, Plugin.IconSize.Value, icon, uv);

            float textX = x + Plugin.IconSize.Value + 10f;
            float textY = y + (Plugin.IconSize.Value / 2f) - (Plugin.TextHeight.Value / 2f);

            DrawTextWithShadow(textX, textY, countText);
        }

        private void DrawIconWithShadow(float x, float y, float size, Texture tex, Rect uv)
        {
            Rect shadowRect = new Rect(x + 2, y + 2, size, size);
            Rect mainRect = new Rect(x, y, size, size);

            GUI.color = new Color(0, 0, 0, 0.5f);
            GUI.DrawTextureWithTexCoords(shadowRect, tex, uv);

            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(mainRect, tex, uv);
        }

        private void DrawTextWithShadow(float x, float y, string content)
        {
            if (textStyle == null || shadowStyle == null) return;

            GUI.Label(new Rect(x + 2, y + 2, 200, Plugin.TextHeight.Value), content, shadowStyle);
            GUI.Label(new Rect(x, y, 200, Plugin.TextHeight.Value), content, textStyle);
        }
    }
}