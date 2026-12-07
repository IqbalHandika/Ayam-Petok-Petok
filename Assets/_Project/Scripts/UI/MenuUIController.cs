using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CluckOfTheColosseum
{
    public class MenuUIController : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private string arenaSceneName = "ArenaBattle";
        [SerializeField] private Button startMatchButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button closeControlsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject controlsPanel;

        [Header("Diorama Camera Orbit")]
        [SerializeField] private Transform dioramaCamera;
        [SerializeField] private Vector3 orbitTarget = new Vector3(0f, 1.2f, 0f);
        [SerializeField] private float orbitRadius = 11.5f;
        [SerializeField] private float orbitHeight = 4.2f;
        [SerializeField] private float orbitSpeedDeg = 9f;

        private float currentAngleDeg = -35f;

        private void Awake()
        {
            Time.timeScale = 1f;

            if (startMatchButton != null)
            {
                startMatchButton.onClick.AddListener(OnStartMatchClicked);
            }

            if (controlsButton != null)
            {
                controlsButton.onClick.AddListener(ToggleControlsPanel);
            }

            if (closeControlsButton != null)
            {
                closeControlsButton.onClick.AddListener(() => SetControlsVisible(false));
            }

            if (quitButton != null)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                quitButton.gameObject.SetActive(false);
#else
                quitButton.onClick.AddListener(OnQuitClicked);
#endif
            }

            SetControlsVisible(false);
        }

        private void Start()
        {
            AudioManager.Instance?.PlayMainMenuBGM();
        }

        private void Update()
        {
            if (dioramaCamera == null)
            {
                return;
            }

            currentAngleDeg += orbitSpeedDeg * Time.deltaTime;
            float rad = currentAngleDeg * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(
                Mathf.Sin(rad) * orbitRadius,
                orbitHeight,
                Mathf.Cos(rad) * orbitRadius);

            dioramaCamera.position = pos;
            dioramaCamera.LookAt(orbitTarget);
        }

        public void OnStartMatchClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            Time.timeScale = 1f;
            SceneManager.LoadScene(arenaSceneName);
        }

        public void ToggleControlsPanel()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (controlsPanel != null)
            {
                controlsPanel.SetActive(!controlsPanel.activeSelf);
            }
        }

        public void SetControlsVisible(bool visible)
        {
            if (controlsPanel != null)
            {
                controlsPanel.SetActive(visible);
            }
        }

        public void OnQuitClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
