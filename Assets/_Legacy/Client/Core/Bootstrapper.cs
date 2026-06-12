using UnityEngine;
using UnityEngine.SceneManagement;

namespace Legacy.Client.Core
{
    public class Bootstrapper : MonoBehaviour
    {
        [SerializeField] private string loginSceneName = "SC_Login";

        private void Start()
        {
            SceneManager.LoadScene(loginSceneName, LoadSceneMode.Single);
        }
    }
}