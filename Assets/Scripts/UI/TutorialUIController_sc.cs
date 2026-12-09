
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


public class TutorialUIController_sc : MonoBehaviour
{


    [SerializeField] RectTransform PlayerPanel;
    private Vector2 PlayerPanelAttackPhasePos = new Vector2(0, -339);
    private Vector2 PlayerPanelDefencePhasePos = new Vector2(0,-599);
    private Vector2 PlayerPanelPos; 


    [SerializeField] float speed = 5f;

   


    [SerializeField] RectTransform EnemyHealth;
    [SerializeField] RectTransform PlayerHealth;
    private Vector2 PlayerHealthPos = new Vector2(423.16f, -0.78f);
    private Vector2 EnemyHealthPos =  new Vector2(-420.29f, -0.39f);


    [SerializeField] GameObject gameUIElements;
    [SerializeField] GameObject pauseMenu;

    [SerializeField] RectTransform Parry;
    [SerializeField] RawImage ParryImage;
    [SerializeField] Texture[] images;
    private Vector2 ParryPos =  new Vector2(0.00f, -4.00f);

    [SerializeField] RectTransform PowerBar;

    [SerializeField] Button[] powerButtons;
    [SerializeField] TextMeshProUGUI AttackAnimText;
    [SerializeField] Button[] normalButtons;
    [SerializeField] TextMeshProUGUI TutorialText;

    private int TutorialIndex = 0;

    private void Start()
    {
        TutorialText.text = "Oyuna hoþgeldin\r\nÝlk saldýrý turu senin \r\nAttackA-D'den birini seç";
        foreach (Button button in powerButtons)
        {
            button.interactable = false;
        }
        foreach (Button button in normalButtons)
        {
            button.interactable = true;
        }
        pauseMenu.SetActive(false);
        GameStateController_sc.setGamePaused(false);
        PlayerPanelPos = PlayerPanelAttackPhasePos;
        PlayerPanel.anchoredPosition = PlayerPanelAttackPhasePos;
        PlayerHealth.anchoredPosition = PlayerHealthPos;
        EnemyHealth.anchoredPosition = EnemyHealthPos;
        Parry.anchoredPosition = ParryPos;
    }

    public void TutorialDecreaseEnemyHealth(int health)
    {
        GameStateController_sc.decrementEnemyHealth(health);
        UpdateEnemyHealthBar();
    }
    public void TutorialDecreasePlayerHealth(int health)
    {
        GameStateController_sc.decrementPlayerHealth(health);
        UpdatePlayerHealthBar();
    }
    public void TutorialIncrementPower(int power)
    {
        GameStateController_sc.incrementPlayerPower(power);
        UpdatePowerBar();
    }
    public void TutorialDecreasePower()
    {
        GameStateController_sc.setPlayerPower(0);
        UpdatePowerBar();
    }

    public void CheckButtons()
    {
        foreach (Button button in powerButtons) 
        {
            if(GameStateController_sc.getPlayerPower() == GameStateController_sc.GetMaxPower())
            {
                button.interactable = true;
            }
            else button.interactable = false;
        }

    }



    public void SwitchPhase()// phase deðiþikliðinde çaðýrýlacak
    {
        if (GameStateController_sc.getGamePhase() == GamePhase.gamePhase.playerAttack)
        {
            PlayerPanelPos = PlayerPanelAttackPhasePos;
            //CheckButtons();
            foreach (Button button in normalButtons)
            {
                if (TutorialIndex > 3) return;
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
            foreach(Button button in powerButtons)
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

    AttackInput.attackInput Mainattack;
    public void TutorialAttack(int index)
    {
        Mainattack = GameStateController_sc.Attacks[index];
        AttackAnimText.text = ""+ (index==0? "Attack A" : index==1? "Attack B" : index==2? "Attack C" : index==3? "Attack D" : index==4? "Combo":"Heavy");
        
        GameStateController_sc.nextGamePhase();
        SwitchPhase();
        StartCoroutine(TutorialAttackWait(Mainattack));

    }
    int TutorialEnemyAttackIndex;
    
    IEnumerator ComboAttack(AttackInput.attackInput attack)
    {

        yield return new WaitForSeconds(attack.speed);
        TutorialDecreaseEnemyHealth((int)attack.attackDamage);
        TutorialIncrementPower(10);
    }
    bool Combo = false;
    IEnumerator TutorialAttackWait(AttackInput.attackInput attack)
    {
        if (attack.attackId != 4)
        {
            yield return new WaitForSeconds(attack.speed);
            TutorialDecreaseEnemyHealth((int)attack.attackDamage);
            TutorialIncrementPower(10);
        }
        else if(attack.attackId == 4)
        {
            Combo = true;
            GameStateController_sc.setPlayerPower(0);
            for(int i = 0; i < 3; i++)
            {
                
                AttackInput.attackInput comboAttack = GameStateController_sc.Attacks[Random.Range(0, 4)];
                StartCoroutine(ComboAttack(comboAttack));
                yield return new WaitForSeconds(comboAttack.speed);

            }
            GameStateController_sc.nextGamePhase();
            SwitchPhase();
            yield return new WaitForSeconds(1);
            for(int i = 0; i < 3; i++)
            {
                TutorialEnemyAttackIndex = Random.Range(0, 4);
                Mainattack = GameStateController_sc.Attacks[TutorialEnemyAttackIndex];
                TutorialDefence(TutorialEnemyAttackIndex);
                yield return new WaitForSeconds(attack.speed + 1);

            }
           

        }
        AttackAnimText.text = " ";
        GameStateController_sc.nextGamePhase();
        TutorialIndex++;
        switch(TutorialIndex){
            case 1:
                TutorialText.text = "Þimdi savunma zamaný";
                break;
            case 4:
                GameStateController_sc.setPlayerPower(GameStateController_sc.GetMaxPower());
                UpdatePowerBar();
                TutorialText.text = "Combo ve heavy power ile kullanýlabilir \n þimdi combo'yu seç";
                powerButtons[0].interactable = true;
                foreach(Button button in normalButtons)
                {
                    button.interactable = false;
                }
                break;
            case 5:
                GameStateController_sc.setPlayerPower(GameStateController_sc.GetMaxPower());
                UpdatePowerBar();
                GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);
                SwitchPhase();
                TutorialText.text = "Þimdi de Heavy dene";
                powerButtons[1].interactable = true;
                foreach (Button button in normalButtons)
                {
                    button.interactable = false;
                }  
                break;
            case 6:
                TutorialEnemyAttackIndex = 5;
                TutorialDefence(TutorialEnemyAttackIndex);
                Mainattack = GameStateController_sc.Attacks[TutorialEnemyAttackIndex];
                break;

        }
        if (TutorialIndex < 5)
        {
            TutorialEnemyAttackIndex = Random.Range(0, 4);
            TutorialDefence(TutorialEnemyAttackIndex);
        }
        
    }


    public void TutorialDefence(int index)
    {
        AttackInput.attackInput attack = GameStateController_sc.Attacks[index];
        Parry.localScale = Vector3.one;
        AttackAnimText.text = "Attack " + (index == 0 ? "A Press W " : index == 1 ? "B Press A" : index == 2 ? "C Press S" : index==3? "D Press D": "H Press K");
        StartCoroutine(ProcessParry(attack));
    }
    float elapsed = 0;
    bool Defended = false;
    bool failed = false;
    IEnumerator ProcessParry(AttackInput.attackInput attack)
    {
        elapsed = 0;
        Defended = false;
        failed = false;
        if(attack.attackId !=5)
        { 
            while (elapsed < attack.speed/3 || failed)
            {
            if (Defended || failed) break;
            elapsed += Time.deltaTime;
            float scale = (attack.speed-elapsed) / attack.speed;
            Parry.localScale =  new Vector3(scale, scale, scale);
            ParryImage.texture = images[0]; 
            yield return null;
            }
            while (elapsed < attack.speed || failed)
            {
                if (Defended || failed) break;
                elapsed += Time.deltaTime;
                float scale = (attack.speed - elapsed) / attack.speed;
                Parry.localScale = new Vector3(scale, scale, scale);
                ParryImage.texture = images[1];
                yield return null;
            }
        }
        else
        {
            while (elapsed < attack.speed || failed)
            {
                if (Defended || failed) break;
                elapsed += Time.deltaTime;
                float scale = (attack.speed - elapsed) / attack.speed;
                Parry.localScale = new Vector3(scale, scale, scale);
                ParryImage.texture = images[2];
                yield return null;
            }
        }
        if (!Defended || failed) TutorialDecreasePlayerHealth((int)attack.attackDamage);
        Parry.localScale = Vector3.zero;
        
    }
    public void OnDefence(InputValue value)
    {
        Vector3 Defence = value.Get<Vector3>();
        if (GameStateController_sc.getGamePhase() == GamePhase.gamePhase.playerDefence)
        {
            
            if (Defence == Vector3.zero) return;
            
            switch (TutorialEnemyAttackIndex)
            {
                
                case 0:
                    if(Defence.y == 1)
                    {
                        if (elapsed < Mainattack.speed / 3)
                        {
                            AttackAnimText.text = "Parried";
                            
                        }
                        else if(elapsed < Mainattack.speed)
                        {
                            AttackAnimText.text = "Blocked";
                            TutorialDecreasePlayerHealth((int)Mainattack.attackDamage/2);
                            
                        }
                        Defended = true;
                    }
                    break;
                case 1:
                    if (Defence.x == -1)
                    {
                        if (elapsed < Mainattack.speed / 3)
                        {
                            AttackAnimText.text = "Parried";
                            
                        }
                        else if (elapsed < Mainattack.speed)
                        {
                            AttackAnimText.text = "Blocked";
                            TutorialDecreasePlayerHealth((int)Mainattack.attackDamage / 2);
                            
                        }
                        Defended = true;
                    }
                    break;
                case 2:
                    if (Defence.y == -1)
                    {
                        if (elapsed < Mainattack.speed / 3)
                        {
                            AttackAnimText.text = "Parried";
                                
                        }
                        else if (elapsed < Mainattack.speed)
                        {
                            AttackAnimText.text = "Blocked";
                            TutorialDecreasePlayerHealth((int)Mainattack.attackDamage / 2);
                            
                        }
                        Defended = true;
                    }
                    break;
                case 3:
                    if (Defence.x == 1)
                    {
                        if (elapsed < Mainattack.speed / 3)
                        {
                            AttackAnimText.text = "Parried";
                            
                        }
                        else if (elapsed < Mainattack.speed)
                        {
                            AttackAnimText.text = "Blocked";
                            TutorialDecreasePlayerHealth((int)Mainattack.attackDamage / 2);
                            
                        }
                        Defended = true;
                    }
                    break;
                case 5:
                    if (Defence.z == 1) 
                    {
                        
                       if (elapsed < Mainattack.speed)
                        {
                            AttackAnimText.text = "Dodged";

                        }
                        Defended = true;
                    }
                    break;
            }
            if (!Defended)
            {
                AttackAnimText.text = "Failed";
                failed = true;
            }
            if(!Combo)GameStateController_sc.nextGamePhase();
            SwitchPhase();
            TutorialText.text = TutorialIndex == 1 ? "Þimdi biraz saldýrýlarý öðren" : " " ;
        }
    }
}
