using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class SymbolBlurGenerator : EditorWindow
{
    private const string PrefKeyBlurStrength = "LNO_SymbolBlur_Strength";
    private const string OutputFolder = "Assets/SL-LNO/SharedAssets/Assets/Blur";

    [SerializeField] private float blurStrength = 0.18f;

    [MenuItem("Tools/LNO/Generate Blurred Symbols")]
    public static void ShowWindow()
    {
        var win = GetWindow<SymbolBlurGenerator>("Symbol Blur Generator");
        win.blurStrength = EditorPrefs.GetFloat(PrefKeyBlurStrength, 0.18f);
        win.Show();
    }

    private void OnGUI()
    {
        GUILayout.Label("LNO Symbol Vertical Motion Blur", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        blurStrength = EditorGUILayout.Slider("Blur Strength (% of Height)", blurStrength, 0.05f, 0.40f);
        EditorPrefs.SetFloat(PrefKeyBlurStrength, blurStrength);

        EditorGUILayout.HelpBox(
            "Reads the 11 symbol sprites (IDs 1-11) from SlotView, applies a vertical Gaussian motion blur " +
            "with premultiplied alpha (no dark halos), saves to Assets/SL-LNO/SharedAssets/Assets/Blur/, " +
            "matches source TextureImporter settings, and assigns them to SlotView.blurSymbolSprites.",
            MessageType.Info
        );

        EditorGUILayout.Space();
        if (GUILayout.Button("Generate and Assign Blurred Symbols", GUILayout.Height(35)))
        {
            GenerateAll(blurStrength);
        }
    }

    public static void GenerateAll(float strength = 0.18f)
    {
        var slotView = Object.FindFirstObjectByType<SlotView>();
        if (slotView == null)
        {
            Debug.LogError("[SymbolBlurGenerator] SlotView not found in active scene!");
            return;
        }

        var so = new SerializedObject(slotView);

        // Index 0 is unused (Blank removed); indices 1-11 match sl-lno symbol IDs.
        string[] spriteFieldNames = {
            null,
            "spriteRedWild",
            "spriteTripleSeven",
            "spriteDoubleSeven",
            "spriteSingleSeven",
            "spriteB5R",
            "spriteBar",
            "spriteBells",
            "spriteCherries",
            "spriteFreeGames",
            "spriteWheelBonus",
            "spriteRichHits"
        };

        if (!Directory.Exists(OutputFolder))
        {
            Directory.CreateDirectory(OutputFolder);
            AssetDatabase.Refresh();
        }

        Sprite[] generatedSprites = new Sprite[spriteFieldNames.Length];
        int generatedCount = 0;

        for (int i = 1; i < spriteFieldNames.Length; i++)
        {
            var prop = so.FindProperty(spriteFieldNames[i]);
            Sprite srcSprite = prop != null ? prop.objectReferenceValue as Sprite : null;
            if (srcSprite == null)
            {
                Debug.LogWarning($"[SymbolBlurGenerator] Sprite field '{spriteFieldNames[i]}' (ID {i}) is null on SlotView — skipping.");
                continue;
            }

            EditorUtility.DisplayProgressBar(
                "Generating Blurred Symbols",
                $"Processing ID {i}: {srcSprite.name}...",
                (float)i / spriteFieldNames.Length
            );

            Texture2D sourceTex = CopySpriteViaRenderTexture(srcSprite);
            if (sourceTex == null)
            {
                Debug.LogError($"[SymbolBlurGenerator] Failed to read pixels for sprite {srcSprite.name}");
                continue;
            }

            Texture2D blurredTex = ApplyVerticalGaussianBlur(sourceTex, strength);
            Object.DestroyImmediate(sourceTex);

            string destPath = $"{OutputFolder}/{srcSprite.name}_blur.png";
            byte[] pngData = blurredTex.EncodeToPNG();
            Object.DestroyImmediate(blurredTex);

            File.WriteAllBytes(destPath, pngData);
            AssetDatabase.ImportAsset(destPath, ImportAssetOptions.ForceUpdate);

            string srcPath = AssetDatabase.GetAssetPath(srcSprite);
            TextureImporter srcImporter = AssetImporter.GetAtPath(srcPath) as TextureImporter;
            TextureImporter dstImporter = AssetImporter.GetAtPath(destPath) as TextureImporter;

            if (dstImporter != null && srcImporter != null)
            {
                TextureImporterSettings settings = new TextureImporterSettings();
                srcImporter.ReadTextureSettings(settings);
                dstImporter.SetTextureSettings(settings);
                dstImporter.maxTextureSize = srcImporter.maxTextureSize;
                dstImporter.textureCompression = srcImporter.textureCompression;
                dstImporter.SaveAndReimport();
            }

            generatedSprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(destPath);
            if (generatedSprites[i] != null) generatedCount++;
        }

        EditorUtility.ClearProgressBar();
        AssetDatabase.Refresh();

        Undo.RecordObject(slotView, "Assign Blurred Symbol Sprites");
        var blurProp = so.FindProperty("blurSymbolSprites");
        if (blurProp != null)
        {
            blurProp.arraySize = generatedSprites.Length;
            for (int i = 0; i < generatedSprites.Length; i++)
            {
                blurProp.GetArrayElementAtIndex(i).objectReferenceValue = generatedSprites[i];
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(slotView);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log($"<color=green>[SymbolBlurGenerator] Generated and assigned {generatedCount} blurred sprites to SlotView.blurSymbolSprites.</color>");
    }

    private static Texture2D CopySpriteViaRenderTexture(Sprite sprite)
    {
        Texture2D srcTex = sprite.texture;
        RenderTexture rt = RenderTexture.GetTemporary(srcTex.width, srcTex.height, 0, RenderTextureFormat.ARGB32);
        RenderTexture prev = RenderTexture.active;

        Graphics.Blit(srcTex, rt);

        RenderTexture.active = rt;
        Texture2D copy = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        copy.Apply();

        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);

        return copy;
    }

    private static Texture2D ApplyVerticalGaussianBlur(Texture2D source, float strengthRatio)
    {
        int w = source.width;
        int h = source.height;

        Color[] pixels = source.GetPixels();
        float sigma = h * strengthRatio;
        int radius = Mathf.CeilToInt(2.0f * sigma);

        float[] kernel = new float[2 * radius + 1];
        float kernelSum = 0f;
        for (int i = -radius; i <= radius; i++)
        {
            float val = Mathf.Exp(-(i * i) / (2f * sigma * sigma));
            kernel[i + radius] = val;
            kernelSum += val;
        }
        for (int i = 0; i < kernel.Length; i++) kernel[i] /= kernelSum;

        float[] premulR = new float[w * h];
        float[] premulG = new float[w * h];
        float[] premulB = new float[w * h];
        float[] alpha = new float[w * h];

        for (int y = 0; y < h; y++)
        {
            int rowOffset = y * w;
            for (int x = 0; x < w; x++)
            {
                Color c = pixels[rowOffset + x];
                int colIdx = x * h + y;
                premulR[colIdx] = c.r * c.a;
                premulG[colIdx] = c.g * c.a;
                premulB[colIdx] = c.b * c.a;
                alpha[colIdx]   = c.a;
            }
        }

        float[] outR = new float[w * h];
        float[] outG = new float[w * h];
        float[] outB = new float[w * h];
        float[] outA = new float[w * h];

        Parallel.For(0, w, x =>
        {
            int colOffset = x * h;
            for (int y = 0; y < h; y++)
            {
                float rAcc = 0f, gAcc = 0f, bAcc = 0f, aAcc = 0f;
                int kMin = Mathf.Max(-radius, -y);
                int kMax = Mathf.Min(radius, h - 1 - y);

                for (int k = kMin; k <= kMax; k++)
                {
                    float wgt = kernel[k + radius];
                    int sampleIdx = colOffset + y + k;
                    rAcc += premulR[sampleIdx] * wgt;
                    gAcc += premulG[sampleIdx] * wgt;
                    bAcc += premulB[sampleIdx] * wgt;
                    aAcc += alpha[sampleIdx]   * wgt;
                }

                int outIdx = colOffset + y;
                outR[outIdx] = rAcc;
                outG[outIdx] = gAcc;
                outB[outIdx] = bAcc;
                outA[outIdx] = aAcc;
            }
        });

        Color[] outPixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            int rowOffset = y * w;
            for (int x = 0; x < w; x++)
            {
                int colIdx = x * h + y;
                float a = outA[colIdx];
                if (a > 0.0001f)
                {
                    float invA = 1f / a;
                    outPixels[rowOffset + x] = new Color(
                        Mathf.Clamp01(outR[colIdx] * invA),
                        Mathf.Clamp01(outG[colIdx] * invA),
                        Mathf.Clamp01(outB[colIdx] * invA),
                        Mathf.Clamp01(a)
                    );
                }
                else
                {
                    outPixels[rowOffset + x] = Color.clear;
                }
            }
        }

        Texture2D blurred = new Texture2D(w, h, TextureFormat.RGBA32, false);
        blurred.SetPixels(outPixels);
        blurred.Apply();

        return blurred;
    }
}
