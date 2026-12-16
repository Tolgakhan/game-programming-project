using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIController_sc : MonoBehaviour
{
    [SerializeField] RectTransform PlayerPanel;
    private Vector2 PlayerPanelAttackPhasePos = new Vector2(0, -339);
    private Vector2 PlayerPanelDefencePhasePos = new Vector2(0, -599);
    private Vector2 PlayerPanelPos;

    [SerializeField] float speed = 5f;

    [SerializeField] RectTransform EnemyHealth;
    [SerializeField] RectTransform PlayerHealth;
    [SerializeField] RectTransform HealthPanel;
    private Vector2 PlayerHealthPos = new Vector2(423.16f, -0.78f);
    private Vector2 EnemyHealthPos = new Vector2(-420.29f, -0.39f);
    private Vector2 HealthPanelPos = new Vector2(0f, 493.70f);

    [SerializeField] GameObject gameUIElements;
    [SerializeField] GameObject pauseMenu;
    [SerializeField] GameObject GameOverMenu;
    [SerializeField] TextMeshProUGUI winLoseText;

    [SerializeField] RectTransform Parry;
    [SerializeField] RawImage ParryImage;
    [SerializeField] Texture[] images;
    private Vector2 ParryPos = new Vector2(0.00f, -4.00f);

    [SerializeField] RectTransform PowerBar;
    [SerializeField] Button[] powerButtons;
    [SerializeField] Button[] normalButtons;
   

    [SerializeField] GameObject ExitPanel;
    [SerializeField] GameObject MenuPanel;
    private Vector2 ExitPanelPos = new Vector2(0, 0);
    private Vector2 MenuPanelPos = new Vector2(0, 0);

    [SerializeField] AnimationAndSound playerAnS;

    [SerializeField] Player_Controller playerController;

    // [DÜZELTME] Faz değişimini takip edip SwitchPhase() metodunu otomatik tetiklemek için eklendi.
    private GamePhase.gamePhase lastPhase;

    private void Start()
    {
        // [DÜZELTME] GameStateController_sc değişkenleri static olduğu için önceki oturumdan kalan
        // inBetween fazı veya eski can/güç değerleri yeni maça taşınıyordu. Maç başında sıfırlandı.
        Time.timeScale = 1f;
        GameStateController_sc.setGamePaused(false);
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);
        GameStateController_sc.setPlayerHealth(GameStateController_sc.GetMaxHealth());
        GameStateController_sc.setEnemyHealth(GameStateController_sc.GetMaxHealth());
        GameStateController_sc.setPlayerPower(0f);
        GameStateController_sc.setEnemyPower(0f);

        lastPhase = GameStateController_sc.getGamePhase();

        foreach (Button button in powerButtons)
        {
            button.interactable = false;
        }
        foreach (Button button in normalButtons)
        {
            button.interactable = true;
        }

        gameUIElements.SetActive(true);
        pauseMenu.SetActive(false);
        GameOverMenu.SetActive(false);
        MenuPanel.SetActive(false);
        PlayerPanelPos = PlayerPanelAttackPhasePos;
        PlayerPanel.anchoredPosition = PlayerPanelAttackPhasePos;
        PlayerHealth.anchoredPosition = PlayerHealthPos;
        EnemyHealth.anchoredPosition = EnemyHealthPos;
        HealthPanel.anchoredPosition = HealthPanelPos;
        Parry.anchoredPosition = ParryPos;

        // [DÜZELTME] Oyun açılışında parry halkasının ekran ortasında açık kalmaması için sıfırlandı.
        Parry.localScale = Vector3.zero;

        PlayerHealth.localScale = Vector3.one;
        EnemyHealth.localScale = Vector3.one;
        PowerBar.localScale = Vector3.zero;

        ExitPanel.SetActive(false);
        MenuPanel.SetActive(false);
        ExitPanel.GetComponent<RectTransform>().anchoredPosition = ExitPanelPos;
        MenuPanel.GetComponent<RectTransform>().anchoredPosition = MenuPanelPos;
    }

    public void SwitchPhase() // phase değişikliğinde çağırılacak
    {
        if (GameStateController_sc.getGamePhase() == GamePhase.gamePhase.playerAttack)
        {
            PlayerPanelPos = PlayerPanelAttackPhasePos;

            foreach (Button button in normalButtons)
            {
                button.interactable = true;
            }

            // [DÜZELTME] Güç 50'nin altındaysa özel saldırı butonlarının durumunu net kontrol etmek için bool kullanıldı.
            bool canUsePower = GameStateController_sc.getPlayerPower() >= 50;
            foreach (Button button in powerButtons)
            {
                button.interactable = canUsePower;
            }
        }
        else
        {
            PlayerPanelPos = PlayerPanelDefencePhasePos;
            foreach (Button button in normalButtons)
            {
                button.interactable = false;
            }
            foreach (Button button in powerButtons)
            {
                button.interactable = false;
            }
        }
    }

    private void Update()
    {
        MovePanels();

        // [DÜZELTME] Can ve güç barlarının hasar/kullanım anında ekranda otomatik güncellenmesi sağlandı.
        UpdateHealthBar();
        UpdatePowerBar();

        // [DÜZELTME] Faz her değiştiğinde SwitchPhase() otomatik tetiklenerek panel ve butonlar güncellenir.
        GamePhase.gamePhase currentPhase = GameStateController_sc.getGamePhase();
        if (currentPhase != lastPhase)
        {
            lastPhase = currentPhase;
            SwitchPhase();
        }
    }

    private void MovePanels()
    {
        PlayerPanel.anchoredPosition = Vector2.MoveTowards(PlayerPanel.anchoredPosition, PlayerPanelPos, speed * Time.deltaTime);
    }

    #region health
    public void UpdateHealthBar()
    {
        PlayerHealth.localScale = new Vector3(GameStateController_sc.getPlayerHealth() / GameStateController_sc.GetMaxHealth(), 1, 1);
        EnemyHealth.localScale = new Vector3(GameStateController_sc.getEnemyHealth() / GameStateController_sc.GetMaxHealth(), 1, 1);
        if(GameStateController_sc.getPlayerHealth() <= 0 || GameStateController_sc.getEnemyHealth() <= 0)
        {
            GameStateController_sc.setGamePaused(true);
            Time.timeScale = 0;
            GameOverMenu.SetActive(true);
            winLoseText.text = GameStateController_sc.getPlayerHealth()<=0? "You Lose":"You Win" ;
        }
    }
    #endregion

    #region power
    public void UpdatePowerBar()
    {
        PowerBar.localScale = new Vector3(GameStateController_sc.getPlayerPower() / GameStateController_sc.GetMaxPower(), 1, 1);
    }
    #endregion

    public void RestartGame()
    {
        SceneManager.LoadScene("Game");
    }


    #region pauseMenu

 
    public void pauseGame()
    {
        Time.timeScale = 0;
        gameUIElements.SetActive(false);
        pauseMenu.SetActive(true);
        GameStateController_sc.setGamePaused(true);
    }

    public void UnPauseGame()
    {
        Time.timeScale = 1;
        gameUIElements.SetActive(true);
        pauseMenu.SetActive(false);
        GameStateController_sc.setGamePaused(false);
    }

    public void swapGamePaused()
    {
        if (GameStateController_sc.getGamePaused())
        {
            UnPauseGame();
        }
        else
        {
            pauseGame();
        }
    }

    public void exitGame()
    {
        ExitPanel.SetActive(true);
    }

    public void exitGameConfirm(bool confirm)
    {
        if (confirm)
        {
            Application.Quit();
        }
        else
        {
            ExitPanel.SetActive(false);
        }
    }

    public void loadMainMenu()
    {
        MenuPanel.SetActive(true);
    }

    public void mainMenuConfirm(bool confirm)
    {
        if (confirm)
        {
            Time.timeScale = 1;
            SceneManager.LoadScene("MainMenu");
        }
        else
        {
            MenuPanel.SetActive(false);
        }
    }
    #endregion

    public void ProcessAttack(int index)
    {
        foreach (Button button in normalButtons)
        {
            button.interactable = false;
        }
        foreach (Button button in powerButtons)
        {
            button.interactable = false;
        }
        
        playerController.ProcessAttack(index);
    }

    public void ProcessDefence(AttackInput.attackInput attack)
    {
        Parry.localScale = Vector3.one;
        Debug.Log("attack :" + attack.attackId);
        StartCoroutine(ProcessParry(attack));
    }

    bool exitParry = false;
    public void ExitParry()
    {
        exitParry = true;
    }

    IEnumerator ProcessParry(AttackInput.attackInput attack)
    {
        float elapsed = 0;
        if (attack.attackId == 5)
        {
            while (elapsed < attack.speed)
            {
                if (exitParry) break;
                elapsed += Time.deltaTime;
                float scale = (attack.speed - elapsed) / attack.speed;
                Parry.localScale = new Vector3(scale, scale, scale);
                ParryImage.texture = images[2];
                yield return null;
            }
        }
        else
        {
            while (elapsed < attack.speed / 3)
            {
                if (exitParry) break;
                elapsed += Time.deltaTime;
                float scale = (attack.speed - elapsed) / attack.speed;
                Parry.localScale = new Vector3(scale, scale, scale);
                ParryImage.texture = images[0];
                yield return null;
            }
            while (elapsed < attack.speed)
            {
                if (exitParry) break;
                elapsed += Time.deltaTime;
                float scale = (attack.speed - elapsed) / attack.speed;
                Parry.localScale = new Vector3(scale, scale, scale);
                ParryImage.texture = images[1];
                yield return null;
            }
        }
        Parry.localScale = Vector3.zero;
        exitParry = false;
    }
}