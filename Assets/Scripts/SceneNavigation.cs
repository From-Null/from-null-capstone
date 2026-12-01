using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneNavigation : MonoBehaviour
{
    //set by the settings recalibrate button
    public static bool recalibrateOnOpen = false;

    public void OpenARViewer()
    {
        SceneManager.LoadScene("ARViewer");
    }

    public void OpenMainMenu()
    {
        SceneManager.LoadScene("Main");
    }
}