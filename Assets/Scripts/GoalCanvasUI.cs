using UnityEngine;
using UnityEngine.SceneManagement;

// Lives on the GoalCanvas root. The canvas itself starts disabled in the scene, so this
// is found with FindObjectsInactive.Include (see Goal.OnCollisionEnter) rather than
// registering itself in Awake - Awake never runs while the object is inactive.
public class GoalCanvasUI : MonoBehaviour
{
    public void Show()
    {
        gameObject.SetActive(true);
    }

    // Wired to RestartBTN's OnClick() in the GoalCanvas prefab. Reloads whatever scene is
    // currently loaded (SampleScene) rather than hard-coding a name, so it keeps working
    // if the scene is renamed or another hole scene reuses this canvas.
    public void RestartScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
