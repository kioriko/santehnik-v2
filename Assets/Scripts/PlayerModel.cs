using System.Collections.Generic;
using UnityEngine;

// Модель игрока: FBX из Assets/Resources/Models/Player/Player.fbx (сгенерирован в Blender,
// Tools/gen_player_model.py) — торс, голова, две руки и две ноги с пивотами в суставах.
// Если FBX нет — строится старая процедурная модель из примитивов (fallback).
//
// Виды:
//  - от первого лица: тело видно (торс, руки, ноги), голова на слое 8 (скрыта от своей камеры);
//  - правая рука (ArmR) — «рука с предметом»: ею управляет сцена (ShowcaseRig) для поз «достал/убрал»;
//  - лобби/катсцена/трейлер: всё тело.
public class PlayerModel : MonoBehaviour
{
    public Transform modelRoot;
    public Transform torso, head, armL, armR, legL, legR;
    public Transform itemSocket;       // точка предмета в кисти правой руки
    public bool firstPerson = false;   // true — голова/шея/шапка скрыты (слой 8)

    Transform owner;                   // игрок (root)
    readonly List<Renderer> headParts = new List<Renderer>();
    Vector3 torsoBasePos, headBasePos, armLBasePos, armRBasePos;
    Quaternion torsoBaseRot = Quaternion.identity, headBaseRot = Quaternion.identity;
    Quaternion armLBaseRot = Quaternion.identity, armRBaseRot = Quaternion.identity;

    // --- совместимость со сценой катсцен ---
    float phase = 0f;
    float swingAmt = 0f;
    bool cutsceneMode = false;

    public void BuildForShowcase(bool animate = false)
    {
        if (modelRoot != null) return;
        showcaseMode = true;
        Build();
        firstPerson = false;
        SetBodyVisible(true);
        SetFirstPersonVisibility(false);
    }

    void Start()
    {
        if (modelRoot == null) EnsureBuilt();
    }

    public void EnsureBuilt()
    {
        if (modelRoot != null) return;
        Build();
    }

    public void AttachTo(Transform player)
    {
        owner = player;
    }

    // Переключение вида «от первого лица»: голова скрывается, тело (торс/руки/ноги) остаётся видно.
    public void SetFirstPersonVisibility(bool on)
    {
        firstPerson = on;
        if (!on)
        {
            foreach (var r in headParts)
                if (r != null) r.gameObject.layer = 9;
            return;
        }
        if (head != null)
        {
            foreach (var r in head.GetComponentsInChildren<Renderer>(true))
                r.gameObject.layer = HiddenLayer;
        }
        // у старой процедурной модели скрывалась только голова/шапка —
        // закрываем весь список headParts (дублируем на случай fallback)
        foreach (var r in headParts)
            if (r != null && r.transform.IsChildOf(head != null ? head : transform))
                r.gameObject.layer = HiddenLayer;
    }

    // Вся модель скрыта/видна целиком (трейлер, интро).
    public void SetBodyVisible(bool on)
    {
        if (modelRoot != null) modelRoot.gameObject.SetActive(on);
    }

    // ======================================================================
    // Построение
    // ======================================================================

    bool showcaseMode = false;

    void Build()
    {
        owner = transform;
        modelRoot = new GameObject("Body").transform;
        modelRoot.SetParent(transform, false);

        CostumeCatalog.Costume suitCos = null;
        try { suitCos = CostumeCatalog.Equipped("suit"); } catch { suitCos = null; }
        string modelRes = "Models/Player/Player";
        if (suitCos != null && !string.IsNullOrEmpty(suitCos.model)) modelRes = "Models/Player/" + suitCos.model;
        var fbx = Resources.Load<GameObject>(modelRes);
        if (fbx == null) fbx = Resources.Load<GameObject>("Models/Player/Player");
        if (fbx == null)
        {
            BuildFallback();
        }
        else
        {
            var inst = Instantiate(fbx, modelRoot, false);
            inst.name = "PlayerMesh";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            Transform t = inst.transform;
            torso = FindPart(t, "Torso");
            head = FindPart(t, "Head");
            armL = FindPart(t, "ArmL");
            armR = FindPart(t, "ArmR");
            legL = FindPart(t, "LegL");
            legR = FindPart(t, "LegR");

            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);

            // материалы: FBX несёт свои (Blender-цвета), заменяем на URP/Lit, если шейдер не URP
            var matCache = new Dictionary<string, Material>();
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                // у части может быть несколько под-материалов (PM_Jacket, PM_Accent, PM_Glove…) — правим все слоты
                var mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    var src = mats[mi];
                    if (src == null) continue;
                    string key = src.name;
                    if (!matCache.ContainsKey(key))
                    {
                        var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                        if (sh != null && src.shader != sh)
                        {
                            Color col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor")
                                : (src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white);
                            var m = new Material(sh);
                            m.color = col;
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
                            matCache[key] = m;
                        }
                        else matCache[key] = src;
                    }
                    mats[mi] = matCache[key];
                }
                r.sharedMaterials = mats;
            }

            // FBX после импорта приходит с белым _BaseColor: восстанавливаем цвета по имени PM_* материала.
            Color[] palette = { new Color(0.13f, 0.19f, 0.27f), new Color(0.075f, 0.10f, 0.14f), new Color(0.105f, 0.115f, 0.13f),
                new Color(0.13f, 0.14f, 0.165f), new Color(0.74f, 0.57f, 0.45f), new Color(0.05f, 0.045f, 0.04f), new Color(0.022f, 0.022f, 0.025f),
                new Color(0.13f, 0.15f, 0.19f), new Color(0.055f, 0.05f, 0.045f), new Color(0.07f, 0.075f, 0.085f), new Color(0.93f, 0.64f, 0.10f),
                new Color(0.62f, 0.65f, 0.68f), new Color(0.11f, 0.085f, 0.065f), new Color(0.85f, 0.84f, 0.81f), new Color(0.025f, 0.02f, 0.018f) };
            string[] names = { "PM_Jacket", "PM_JacketTrim", "PM_Vest", "PM_Pants", "PM_Skin", "PM_Boots", "PM_Sole", "PM_Hat", "PM_Belt",
                "PM_Glove", "PM_Accent", "PM_Metal", "PM_Hair", "PM_EyeWhite", "PM_EyeDark" };
            foreach (var kv in matCache)
            {
                var m = kv.Value;
                if (m == null) continue;
                int idx = System.Array.IndexOf(names, kv.Key);
                if (idx < 0) continue;
                Color col = palette[idx];
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                if (m.HasProperty("_Smoothness"))
                    m.SetFloat("_Smoothness", kv.Key == "PM_Metal" ? 0.55f : (kv.Key == "PM_Skin" ? 0.3f : 0.15f));
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", kv.Key == "PM_Metal" ? 0.8f : 0f);
            }

            // Костюм персонажа: модель подобрана выше; здесь перекраска куртки, жилета, штанов и акцента.
            if (suitCos != null)
            {
                Color jc = CostumeCatalog.Col(suitCos.rgb);
                Color ac = CostumeCatalog.Col(suitCos.rgb2);
                TintSuit(matCache, "PM_Jacket", jc);
                TintSuit(matCache, "PM_JacketTrim", Color.Lerp(jc, Color.white, 0.2f) * 0.85f);
                TintSuit(matCache, "PM_Vest", Color.Lerp(jc, Color.black, 0.35f));
                TintSuit(matCache, "PM_Pants", Color.Lerp(jc, Color.black, 0.55f));
                TintSuit(matCache, "PM_Glove", Color.Lerp(jc, Color.black, 0.2f));
                TintSuit(matCache, "PM_Accent", ac);
            }

            itemSocket = new GameObject("ItemSocket").transform;
            itemSocket.SetParent(armR != null ? armR : t, false);
            itemSocket.localPosition = new Vector3(0f, -0.60f, 0.06f);
            itemSocket.localRotation = Quaternion.identity;
        }

        // базовые позы суставов
        if (torso != null) { torsoBasePos = torso.localPosition; torsoBaseRot = torso.localRotation; }
        if (head != null) { headBasePos = head.localPosition; headBaseRot = head.localRotation; }
        if (armL != null) { armLBasePos = armL.localPosition; armLBaseRot = armL.localRotation; }
        if (armR != null) { armRBasePos = armR.localPosition; armRBaseRot = armR.localRotation; }
        if (legL != null) { legLBasePos = legL.localPosition; legLBaseRot = legL.localRotation; }
        if (legR != null) { legRBasePos = legR.localPosition; legRBaseRot = legR.localRotation; }

        headParts.Clear();
        if (head != null)
            foreach (var r in head.GetComponentsInChildren<Renderer>(true)) headParts.Add(r);

        if (!showcaseMode) SetFirstPersonVisibility(true);
    }

    // Ищем именно объект-часть тела: у него есть MeshRenderer, а не рендерер/материал с тем же именем.
    Transform FindPart(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != name) continue;
            if (t.GetComponent<MeshRenderer>() == null) continue;
            return t;
        }
        return null;
    }

    // ======================================================================
    // Fallback: старая процедурная модель (если FBX не загрузился)
    // ======================================================================

    void BuildFallback()
    {
        Color jacketC = new Color(0.17f, 0.22f, 0.29f);
        Color pantsC = new Color(0.13f, 0.14f, 0.16f);
        CostumeCatalog.Costume suitCos = null;
        try { suitCos = CostumeCatalog.Equipped("suit"); } catch { suitCos = null; }
        if (suitCos != null)
        {
            jacketC = CostumeCatalog.Col(suitCos.rgb);
            pantsC = Color.Lerp(jacketC, Color.black, 0.55f);
        }
        var jacket = Mat(jacketC);
        var pants = Mat(pantsC);
        var skin = Mat(new Color(0.74f, 0.57f, 0.45f));
        var boots = Mat(new Color(0.07f, 0.06f, 0.05f));
        var hat = Mat(new Color(0.13f, 0.14f, 0.17f));
        var belt = Mat(new Color(0.06f, 0.06f, 0.07f));

        torso = new GameObject("Torso").transform;
        torso.SetParent(modelRoot, false);
        Add(torso, PrimitiveType.Cube, "Hips", new Vector3(0f, 0.93f, 0f), new Vector3(0.36f, 0.20f, 0.23f), pants, true);
        Add(torso, PrimitiveType.Cube, "Belt", new Vector3(0f, 1.045f, 0f), new Vector3(0.385f, 0.065f, 0.25f), belt, true);
        Add(torso, PrimitiveType.Capsule, "Torso", new Vector3(0f, 1.27f, 0f), new Vector3(0.42f, 0.26f, 0.29f), jacket, true);

        head = new GameObject("Head").transform;
        head.SetParent(modelRoot, false);
        Add(head, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.63f, 0f), new Vector3(0.225f, 0.245f, 0.23f), skin, true);
        Add(head, PrimitiveType.Sphere, "HatTop", new Vector3(0f, 1.70f, 0f), new Vector3(0.26f, 0.17f, 0.26f), hat, true);

        armL = Limb(modelRoot, "ArmL", new Vector3(-0.29f, 1.44f, 0f));
        Add(armL, PrimitiveType.Capsule, "SleeveL", new Vector3(0f, -0.29f, 0f), new Vector3(0.115f, 0.29f, 0.115f), jacket);
        Add(armL, PrimitiveType.Sphere, "GloveL", new Vector3(0f, -0.62f, 0f), new Vector3(0.125f, 0.15f, 0.12f), jacket);

        armR = Limb(modelRoot, "ArmR", new Vector3(0.29f, 1.44f, 0f));
        Add(armR, PrimitiveType.Capsule, "SleeveR", new Vector3(0f, -0.29f, 0f), new Vector3(0.115f, 0.29f, 0.115f), jacket);
        Add(armR, PrimitiveType.Sphere, "GloveR", new Vector3(0f, -0.62f, 0f), new Vector3(0.125f, 0.15f, 0.12f), jacket);

        legL = Limb(modelRoot, "LegL", new Vector3(-0.10f, 0.90f, 0f));
        Add(legL, PrimitiveType.Capsule, "LegL", new Vector3(0f, -0.36f, 0f), new Vector3(0.155f, 0.37f, 0.16f), pants);
        Add(legL, PrimitiveType.Cube, "BootL", new Vector3(0f, -0.79f, 0.045f), new Vector3(0.17f, 0.15f, 0.29f), boots);

        legR = Limb(modelRoot, "LegR", new Vector3(0.10f, 0.90f, 0f));
        Add(legR, PrimitiveType.Capsule, "LegR", new Vector3(0f, -0.36f, 0f), new Vector3(0.155f, 0.37f, 0.16f), pants);
        Add(legR, PrimitiveType.Cube, "BootR", new Vector3(0f, -0.79f, 0.045f), new Vector3(0.17f, 0.15f, 0.29f), boots);

        itemSocket = new GameObject("ItemSocket").transform;
        itemSocket.SetParent(armR, false);
        itemSocket.localPosition = new Vector3(0f, -0.62f, 0.0f);
    }

    void TintSuit(Dictionary<string, Material> cache, string name, Color c)
    {
        Material m;
        if (cache == null || !cache.TryGetValue(name, out m) || m == null) return;
        c.a = 1f;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        m.color = c;
    }

    Material Mat(Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
        return m;
    }

    Transform Limb(Transform parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    GameObject Add(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat, bool hidden = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (hidden) go.layer = HiddenLayer;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (col != null) { col.enabled = false; Destroy(col); }
        return go;
    }

    // ======================================================================
    // Совместимость: катсцена и трейлер
    // ======================================================================

    public void SetCutscene(bool on)
    {
        EnsureBuilt();
        cutsceneMode = on;
        if (!on) ResetPose();
    }

    public void ResetPose()
    {
        if (modelRoot != null)
        {
            modelRoot.localPosition = Vector3.zero;
            modelRoot.localRotation = Quaternion.identity;
        }
        if (torso != null) { torso.localPosition = torsoBasePos; torso.localRotation = torsoBaseRot; }
        if (head != null) { head.localPosition = headBasePos; head.localRotation = headBaseRot; }
        if (armL != null) { armL.localPosition = armLBasePos; armL.localRotation = armLBaseRot; }
        if (armR != null) { armR.localPosition = armRBasePos; armR.localRotation = armRBaseRot; }
        if (legL != null) { legL.localPosition = legLBasePos; legL.localRotation = legLBaseRot; }
        if (legR != null) { legR.localPosition = legRBasePos; legR.localRotation = legRBaseRot; }
        phase = 0f; swingAmt = 0f;
    }

    Vector3 legLBasePos, legRBasePos;
    Quaternion legLBaseRot = Quaternion.identity, legRBaseRot = Quaternion.identity;

    public void CutscenePose(float legL_, float legR_, float armL_, float armR_, float lean = 0f, float armLZ = 0f, float armRZ = 0f)
    {
        EnsureBuilt();
        if (legL != null) legL.localRotation = legLBaseRot * Quaternion.Euler(legL_, 0f, 0f);
        if (legR != null) legR.localRotation = legRBaseRot * Quaternion.Euler(legR_, 0f, 0f);
        if (armL != null) armL.localRotation = armLBaseRot * Quaternion.Euler(armL_, 0f, armLZ);
        if (armR != null) armR.localRotation = armRBaseRot * Quaternion.Euler(armR_, 0f, armRZ);
        if (modelRoot != null) modelRoot.localRotation = Quaternion.Euler(lean, 0f, 0f);
    }

    public void SetRootOffset(Vector3 offset)
    {
        if (modelRoot != null) modelRoot.localPosition = offset;
    }

    // Правой рукой (рукой с предметом) управляет LocationBootstrap через этот рантайм-риг:
    // он выставляет поворот/позицию ArmR и сокет ItemSocket каждым кадром.
    public const int HiddenLayer = 8;

    void Update()
    {
        if (cutsceneMode || !firstPerson) return;
        if (owner == null) return;
        var cc = owner.GetComponent<CharacterController>();
        if (cc == null) return;

        Vector3 v = cc.velocity;
        float sp = Mathf.Sqrt(v.x * v.x + v.z * v.z);
        float target = (cc.isGrounded && sp > 0.3f) ? 1f : 0f;
        swingAmt = Mathf.Lerp(swingAmt, target, Time.deltaTime * 8f);

        if (swingAmt > 0.01f)
        {
            phase += Time.deltaTime * (4.5f + sp * 1.2f);
            float s = Mathf.Sin(phase) * 28f * swingAmt;
            if (legL != null) legL.localRotation = legLBaseRot * Quaternion.Euler(s, 0f, 0f);
            if (legR != null) legR.localRotation = legRBaseRot * Quaternion.Euler(-s, 0f, 0f);
            if (armL != null) armL.localRotation = armLBaseRot * Quaternion.Euler(-s * 1.4f, 0f, 0f);
            // правая рука управляется предметом (SetArmRPose), поэтому не трогаем
            if (modelRoot != null) modelRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(phase)) * 0.018f * swingAmt, 0f);
        }
        else
        {
            if (legL != null) legL.localRotation = legLBaseRot;
            if (legR != null) legR.localRotation = legRBaseRot;
            if (armL != null) armL.localRotation = armLBaseRot;
            if (modelRoot != null) modelRoot.localPosition = Vector3.zero;
        }
    }
}
