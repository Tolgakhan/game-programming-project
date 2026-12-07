using System.Collections;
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

    private void Start()
    {
        gameUIElements.SetActive(true);
        pauseMenu.SetActive(false);
        GameStateController_sc.setGamePaused(false);
        PlayerPanelPos = PlayerPanelAttackPhasePos;
        PlayerPanel.anchoredPosition = PlayerPanelAttackPhasePos;
        PlayerHealth.anchoredPosition = PlayerHealthPos;
        EnemyHealth.anchoredPosition = EnemyHealthPos;
        HealthPanel.anchoredPosition = HealthPanelPos;
        Parry.anchoredPosition = ParryPos;
    }

    public void tempDecreaseHealth()
    {
        GameStateController_sc.decrementEnemyHealth(10);
        GameStateController_sc.decrementPlayerHealth(10);
        UpdateEnemyHealthBar();
        UpdatePlayerHealthBar();
    }
    public void tempIncrementPower()
    {
        GameStateController_sc.incrementPlayerPower(10);
        UpdatePowerBar();
    }
    public void tempDecreasePower()
    {
        GameStateController_sc.setPlayerPower(0);
        UpdatePowerBar();
    }

    public void SwitchPhase()// phase deðiþikliðinde çaðýrýlacak
    {
        if (GameStateController_sc.getGamePhase() == GamePhase.gamePhase.playerDefence )
        {
            PlayerPanelPos = PlayerPanelAttackPhasePos;
            GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);// temp
        }
        else
        {
            PlayerPanelPos = PlayerPanelDefencePhasePos;
            GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerDefence);// temp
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
    public void UpdatePlayerHealthBar()
    {
        PlayerHealth.localScale = new Vector3(GameStateController_sc.getPlayerHealth() / GameStateController_sc.GetMaxHealth(), 1, 1); 
    }
    public void UpdateEnemyHealthBar() 
    {
        EnemyHealth.localScale = new Vector3(GameStateController_sc.getEnemyHealth() / GameStateController_sc.GetMaxHealth() , 1 , 1);  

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
    public void exitGame() // oyuncuya emin misin diye sorma olacak
    {
        Application.Quit();
        Debug.Log("Quit");
    }
    public void loadMainMenu()
    {
        SceneManager.LoadScene("MainMenu"); //ana menu açýlacak oyuncuya emin misin diye sorulacak
        Debug.Log("Ana menü");
    }
    public void askMainMenu()
    {

    }

    #endregion

    public void tempAttack(float time)
    {
        AttackInput.attackInput attack = new AttackInput.attackInput();
        attack.speed = time;
        ProcessDefence(attack);
    }

    public void ProcessDefence(AttackInput.attackInput attack)
    { 
        Parry.localScale = Vector3.one;
        StartCoroutine(ProcessParry(attack));
    }
    IEnumerator ProcessParry(AttackInput.attackInput attack)
    {
        float elapsed = 0;
        while (elapsed < attack.speed/3)
        {
            elapsed += Time.deltaTime;
            float scale = (attack.speed-elapsed) / attack.speed;
            Parry.localScale =  new Vector3(scale, scale, scale);
            ParryImage.texture = images[0];
            yield return null;
        }
        while(elapsed < attack.speed)
        {
            elapsed += Time.deltaTime;
            float scale = (attack.speed - elapsed) / attack.speed;
            Parry.localScale = new Vector3(scale, scale, scale);
            ParryImage.texture = images[1];
            yield return null;
        }
        Parry.localScale = Vector3.zero;
    }
}
