using UnityEngine;

// Процедурная 3D-модель кейса для экрана «МАГАЗИН» (строится из примитивов на PBR-текстурах ножей).
// Начало координат — центр кейса; ширина по X, высота по Y, глубина по Z; передняя сторона — +Z.
public static class CaseModel
{
    static Material TexMat(string tex, Color tint, float metallic, float smoothness, Vector2 tiling)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        m.name = "CaseMat_" + tex;
        var baseTex = Resources.Load<Texture2D>("Textures/Knives/" + tex + "_base");
        var normTex = Resources.Load<Texture2D>("Textures/Knives/" + tex + "_normal");
        if (m.HasProperty("_BaseMap"))
        {
            if (baseTex != null) m.SetTexture("_BaseMap", baseTex);
            m.SetTextureScale("_BaseMap", tiling);
        }
        if (m.HasProperty("_MainTex"))
        {
            if (baseTex != null) m.SetTexture("_MainTex", baseTex);
            m.SetTextureScale("_MainTex", tiling);
        }
        if (normTex != null && m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", normTex);
            m.EnableKeyword("_NORMALMAP");
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        return m;
    }

    static Material Plain(Color c, float metallic, float smoothness)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        return m;
    }

    static Material Emission(Color baseCol, Color em, float metallic, float smoothness)
    {
        var m = Plain(baseCol, metallic, smoothness);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", em);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 size, Vector3 euler, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    public static GameObject Build(Transform parent)
    {
        var root = new GameObject("CaseModel");
        root.transform.SetParent(parent, false);
        Transform t = root.transform;

        var mSteel = TexMat("knife_g10", new Color(0.56f, 0.60f, 0.68f), 0.45f, 0.40f, new Vector2(2.2f, 1.4f));          // корпус — тёмный композит
        var mSteelLite = TexMat("knife_steel_dark", new Color(0.74f, 0.80f, 0.90f), 0.92f, 0.52f, new Vector2(2.2f, 1.4f)); // рёбра и накладки
        var mPlate = TexMat("knife_steel_dark", new Color(0.54f, 0.60f, 0.70f), 0.90f, 0.48f, new Vector2(1.6f, 1.6f));
        var mDark = TexMat("knife_black", new Color(0.50f, 0.52f, 0.58f), 0.60f, 0.40f, new Vector2(2f, 2f));
        var mRubber = Plain(new Color(0.09f, 0.095f, 0.105f), 0.05f, 0.22f);
        var mAmber = Emission(new Color(0.95f, 0.64f, 0.12f), new Color(0.95f, 0.55f, 0.10f) * 0.10f, 0.25f, 0.55f);
        var mBrass = Plain(new Color(0.86f, 0.64f, 0.28f), 1f, 0.55f);
        var mBlack = Plain(new Color(0.035f, 0.038f, 0.045f), 0.2f, 0.35f);

        // корпус и крышка
        Part(t, "Seam", PrimitiveType.Cube, new Vector3(0f, 0.015f, 0f), new Vector3(0.450f, 0.007f, 0.290f), Vector3.zero, mBlack);
        Part(t, "Body", PrimitiveType.Cube, new Vector3(0f, -0.036f, 0f), new Vector3(0.455f, 0.098f, 0.296f), Vector3.zero, mSteel);
        Part(t, "Lid", PrimitiveType.Cube, new Vector3(0f, 0.048f, 0f), new Vector3(0.462f, 0.064f, 0.304f), Vector3.zero, mSteel);
        Part(t, "TopPlate", PrimitiveType.Cube, new Vector3(0f, 0.0825f, 0f), new Vector3(0.340f, 0.006f, 0.200f), Vector3.zero, mPlate);
        float[] topRibs = { -0.12f, 0f, 0.12f };
        for (int i = 0; i < topRibs.Length; i++)
            Part(t, "TopRib" + i, PrimitiveType.Cube, new Vector3(topRibs[i], 0.086f, 0f), new Vector3(0.022f, 0.006f, 0.215f), Vector3.zero, mSteelLite);

        // рёбра жёсткости спереди и сзади
        float[] ribs = { -0.19f, -0.114f, -0.038f, 0.038f, 0.114f, 0.19f };
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < ribs.Length; i++)
                Part(t, "Rib", PrimitiveType.Cube, new Vector3(ribs[i], -0.036f, side * 0.150f), new Vector3(0.020f, 0.070f, 0.010f), Vector3.zero, mSteelLite);
        }

        // угловые накладки
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Part(t, "CornerBot", PrimitiveType.Cube, new Vector3(sx * 0.222f, -0.076f, sz * 0.142f), new Vector3(0.050f, 0.050f, 0.050f), Vector3.zero, mDark);
                Part(t, "CornerTop", PrimitiveType.Cube, new Vector3(sx * 0.222f, 0.062f, sz * 0.142f), new Vector3(0.050f, 0.048f, 0.050f), Vector3.zero, mDark);
            }
        }

        // янтарная предупреждающая полоса по корпусу
        Part(t, "AmberBand", PrimitiveType.Cube, new Vector3(0f, -0.060f, 0f), new Vector3(0.472f, 0.016f, 0.312f), Vector3.zero, mAmber);

        // замки-защёлки спереди
        float[] latchX = { -0.135f, 0.135f };
        for (int i = 0; i < latchX.Length; i++)
        {
            float x = latchX[i];
            Part(t, "LatchBase", PrimitiveType.Cube, new Vector3(x, 0.032f, 0.1535f), new Vector3(0.058f, 0.050f, 0.013f), Vector3.zero, mBrass);
            Part(t, "LatchClasp", PrimitiveType.Cube, new Vector3(x, 0.026f, 0.162f), new Vector3(0.036f, 0.036f, 0.010f), Vector3.zero, mSteelLite);
            Part(t, "LatchSlot", PrimitiveType.Cube, new Vector3(x, 0.030f, 0.168f), new Vector3(0.012f, 0.012f, 0.004f), Vector3.zero, mBlack);
        }

        // петли сзади
        for (int i = 0; i < latchX.Length; i++)
        {
            float x = latchX[i];
            Part(t, "HingePlate", PrimitiveType.Cube, new Vector3(x, 0.020f, -0.154f), new Vector3(0.060f, 0.028f, 0.014f), Vector3.zero, mPlate);
            Part(t, "HingeBar", PrimitiveType.Cylinder, new Vector3(x, 0.020f, -0.160f), new Vector3(0.022f, 0.034f, 0.022f), new Vector3(0f, 0f, 90f), mSteelLite);
        }

        // ручка сверху
        float[] hx = { -0.07f, 0.07f };
        for (int i = 0; i < hx.Length; i++)
            Part(t, "HandleMount", PrimitiveType.Cube, new Vector3(hx[i], 0.098f, 0f), new Vector3(0.022f, 0.032f, 0.030f), Vector3.zero, mPlate);
        Part(t, "HandleGrip", PrimitiveType.Cylinder, new Vector3(0f, 0.118f, 0f), new Vector3(0.034f, 0.075f, 0.034f), new Vector3(0f, 0f, 90f), mRubber);

        // эмблема на крышке спереди
        Part(t, "EmblemPlate", PrimitiveType.Cube, new Vector3(0f, 0.052f, 0.1545f), new Vector3(0.110f, 0.042f, 0.006f), Vector3.zero, mPlate);
        Part(t, "EmblemStripe", PrimitiveType.Cube, new Vector3(0f, 0.052f, 0.158f), new Vector3(0.070f, 0.012f, 0.003f), Vector3.zero, mAmber);

        // болты на передней стенке
        float[] boltX = { -0.165f, 0.165f, -0.077f, 0.077f };
        for (int i = 0; i < boltX.Length; i++)
            Part(t, "Bolt", PrimitiveType.Cylinder, new Vector3(boltX[i], -0.012f, 0.1485f), new Vector3(0.020f, 0.004f, 0.020f), new Vector3(90f, 0f, 0f), mBrass);

        return root;
    }
}
