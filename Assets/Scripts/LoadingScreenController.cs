using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LoadingScreenController : MonoBehaviour
{
    // Main Menu ka Play button is se pehle scene ka naam set karega
   public static string sceneToLoad = "Level1";

    [SerializeField] private Slider loadingSlider;
    [SerializeField] private TMP_Text percentText;
    [SerializeField] private float minLoadTime = 2f;

    private void Start()
    {
        StartCoroutine(LoadSceneRoutine());
    }

    private IEnumerator LoadSceneRoutine()
    {
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneToLoad);
        op.allowSceneActivation = false;

        float timer = 0f;
        float shown = 0f;

        while (!op.isDone)
        {
            timer += Time.deltaTime;

            float real = Mathf.Clamp01(op.progress / 0.9f);
            float timeBased = Mathf.Clamp01(timer / minLoadTime);
            float target = Mathf.Min(real, timeBased);

            shown = Mathf.MoveTowards(shown, target, Time.deltaTime);
            loadingSlider.value = shown;
            percentText.text = Mathf.RoundToInt(shown * 100f) + "%";

            if (shown >= 1f && op.progress >= 0.9f)
                op.allowSceneActivation = true;

            yield return null;
        }
    }
}