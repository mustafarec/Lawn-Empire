using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LawnEmpire.Gameplay.Jobs
{
    public sealed class BootController : MonoBehaviour
    {
        [SerializeField] private GameAppController app;

        public bool IsConfigured => app != null && app.IsConfigured;

        public void Configure(GameAppController gameApp)
        {
            app = gameApp;
        }

        private IEnumerator Start()
        {
            if (!IsConfigured)
            {
                Debug.LogError("BootController requires a configured GameAppController.", this);
                yield break;
            }

            yield return null;
            yield return SceneManager.LoadSceneAsync(app.CompanyHubSceneName, LoadSceneMode.Single);
        }
    }
}
