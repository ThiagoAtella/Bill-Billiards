using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MainMenu : MonoBehaviour
{
    public GameObject creditsPanel;

    private void Awake()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Garante os vínculos via código além dos listeners persistentes do Inspector
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj != null)
        {
            BindButton(canvasObj.transform.Find("Btn_Jogar"), PlayGame);
            BindButton(canvasObj.transform.Find("Btn_Creditos"), OpenCredits);
            BindButton(canvasObj.transform.Find("Btn_Sair"), QuitGame);
        }

        if (creditsPanel != null)
        {
            BindButton(creditsPanel.transform.Find("Btn_Voltar"), CloseCredits);
        }
    }

    private void BindButton(Transform btnTransform, UnityEngine.Events.UnityAction action)
    {
        if (btnTransform == null)
            return;

        Button btn = btnTransform.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveListener(action);
            btn.onClick.AddListener(action);
        }
    }

    private void Update()
    {
        if (creditsPanel != null && creditsPanel.activeSelf)
        {
            bool escapePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                escapePressed = true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                escapePressed = true;
            }
#endif
            if (escapePressed)
            {
                CloseCredits();
            }
        }
    }

    // Método para o botão "Jogar"
    public void PlayGame()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    // Método para abrir o painel de Créditos
    public void OpenCredits()
    {
        if (creditsPanel != null)
        {
            creditsPanel.SetActive(true);
        }
    }

    // Método para fechar o painel de Créditos
    public void CloseCredits()
    {
        if (creditsPanel != null)
        {
            creditsPanel.SetActive(false);
        }
    }

    // Método para o botão "Sair"
    public void QuitGame()
    {
        Debug.Log("O jogo fechou!");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
