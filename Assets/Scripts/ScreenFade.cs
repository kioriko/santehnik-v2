using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Плавное затемнение/проявление экрана при переходах (меню <-> игра, смена панелей).
public class ScreenFade : MonoBehaviour
{
    static ScreenFade instance;
    Image image;

    public static ScreenFade Ensure()
    {
        if (instance != null) return instance;

        var go = new GameObject("ScreenFade", typeof(Canvas), typeof(CanvasScaler));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var imgGo = new GameObject("Black", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(go.transform, false);
        var img = imgGo.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 1f);
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var f = go.AddComponent<ScreenFade>();
        f.image = img;
        instance = f;
        return f;
    }

    public float Alpha
    {
        get { return image != null ? image.color.a : 0f; }
    }

    public void SetAlpha(float a)
    {
        if (image == null) return;
        image.color = new Color(0f, 0f, 0f, Mathf.Clamp01(a));
        image.raycastTarget = image.color.a > 0.5f;
    }

    public void FadeIn(float duration = 0.6f)
    {
        StopAllCoroutines();
        StartCoroutine(FadeRoutine(Alpha, 0f, duration));
    }

    public void FadeOut(float duration, Action onDone)
    {
        StopAllCoroutines();
        StartCoroutine(FadeOutRoutine(duration, onDone));
    }

    IEnumerator FadeOutRoutine(float duration, Action onDone)
    {
        SetAlpha(Mathf.Max(Alpha, 0.01f));
        yield return FadeRoutine(Alpha, 1f, duration);
        if (onDone != null) onDone();
    }

    public void FadeToScene(string sceneName, float duration = 0.42f)
    {
        FadeOut(duration, () => SceneManager.LoadScene(sceneName));
    }

    public void FadeOutAndQuit(float duration = 0.3f)
    {
        FadeOut(duration, () => Application.Quit());
    }

    IEnumerator FadeRoutine(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            k = k * k * (3f - 2f * k);
            SetAlpha(Mathf.Lerp(from, to, k));
            yield return null;
        }
        SetAlpha(to);
    }
}
