using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


public class UIController_sc : MonoBehaviour
{


    [SerializeField] RectTransform PlayerPanel;
    private Vector2 PlayerPanelAttackPhasePos = new Vector2(0, -339);
    private Vector2 PlayerPanelDefencePhasePos = new Vector2(0,-599);
    private Vector2 PlayerPanelPos; 


    [SerializeField] float speed = 5f;

   


    [SerializeField] RectTransform EnemyHealth;
    [SerializeField] RectTransform PlayerHealth;
    [SerializeField] RectTransform HealthPanel;
    private Vector2 PlayerHealthPos = new Vector2(423.16f, -0.78f);
    private Vector2 EnemyHealthPos =  new Vector2(-420.29f, -0.39f);
    private Vector2 HealthPanelPos = new Vector2(0f, 493.70f);


    [SerializeField] GameObject gameUIElements;
    [SerializeField] GameObject pauseMenu;

    [SerializeField] RectTransform Parry;
    [SerializeField] RawImage ParryImage;
    [SerializeField] Texture[] images;
    private Vector2 ParryPos =  new Vector2(0.00f, -4.00f);

    [SerializeField] RectTransform PowerBar;
    [SerializeField] Button[] powerButtons;
    [SerializeField] Button[] normalButtons;


    [SerializeField] GameObject ExitPanel;
    [SerializeField] GameObject MenuPanel;
    private Vector2 ExitPanelPos = new Vector2(0,0);
    private Vector2 MenuPanelPos = new Vector2(0,0);
    [SerializeField] PlayerAnimator_sc playerAnimator;

    [SerializeField] Player_Controller playerController;

    private void Start()
    {
        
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
        GameStateController_sc.setGamePaused(false);
        PlayerPanelPos = PlayerPanelAttackPhasePos;
        PlayerPanel.anchoredPosition = PlayerPanelAttackPhasePos;
        PlayerHealth.anchoredPosition = PlayerHealthPos;
        EnemyHealth.anchoredPosition = EnemyHealthPos;
        HealthPanel.anchoredPosition = HealthPanelPos;
        Parry.anchoredPosition = ParryPos;
        PlayerHealth.localScale = Vector3.one;
        EnemyHealth.localScale = Vector3.one;
        PowerBar.localScale = Vector3.zero;
        ExitPanel.SetActive(false);
        MenuPanel.SetActive(false);
        ExitPanel.GetComponent<RectTransform>().anchoredPosition = ExitPanelPos;
        MenuPanel.GetComponent<RectTransform>().anchoredPosition = MenuPanelPos;
    }

 
 


    public void SwitchPhase()// phase deðiþikliðinde çaðýrýlacak
    {
        if (GameStateController_sc.getGamePhase() == GamePhase.gamePhase.playerAttack)
        {
            PlayerPanelPos = PlayerPanelAttackPhasePos;

            foreach (Button button in normalButtons)
            {
                button.interactable = true;
            }
            if (GameStateController_sc.getPlayerPower() >= 50)
              foreach(Button button in powerButtons)
              {
               button.interactable = true;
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
    }
 
    #endregion

    #region power
    public void UpdatePowerBar()
    {
        PowerBar.localScale = new Vector3(GameStateController_sc.getPlayerPower() / GameStateController_sc.GetMaxPower(), 1, 1);
    }

    #endregion

    #region pauseMenu
    public void OnPause()
    {
        swapGamePaused();
    }
 
    public void pauseGame()
    {
        Time.timeScale = 0;
        gameUIElements.SetActive(false);
        pauseMenu.SetActive(true);
        GameStateController_sc.setGamePaused(true);
    }
    public void UnPauseGame()
    {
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
       // StartCoroutine(playerAnimator.AnimationWait(index));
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
        if(attack.attackId == 5)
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
