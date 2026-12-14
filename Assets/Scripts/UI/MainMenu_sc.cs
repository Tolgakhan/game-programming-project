using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu_sc : MonoBehaviour
{
    [SerializeField] GameObject mainMenuPanel;
    [SerializeField] GameObject infoMenuPanel;
    [SerializeField] RectTransform[] mainMenuElements;
    [SerializeField] Vector2[] mainMenuElementsPos;
    [SerializeField] RectTransform[] infoMenuElements;
    [SerializeField] Vector2[] infoMenuElementsPos;
    [SerializeField] GameObject ExitPanel;
    

    private void Start()
    {
        mainMenuPanel.SetActive(true);
        infoMenuPanel.SetActive(false);
        
        for(int i = 0; i < mainMenuElements.Length; i++)
        {
            mainMenuElements[i].anchoredPosition = mainMenuElementsPos[i];
        }
        for(int i = 0; i < infoMenuElements.Length; i++)
        {
            infoMenuElements[i].anchoredPosition = infoMenuElementsPos[i];
        }
     
    }
  

    public void showInfo()
    {
       mainMenuPanel.SetActive(false);
       infoMenuPanel.SetActive(true);
    }
    public void showMainMenu()
    {
        mainMenuPanel.SetActive(true);
        infoMenuPanel.SetActive(false);
    }


    public void loadTutorial() // Tutorial projeden çýkarýlabilir
    {
        SceneManager.LoadScene("Tutorial");
    }

    public void loadTrainedAI()
    {
        GameStateController_sc.SetIsTrained(true);
        SceneManager.LoadScene("Game");
    }

    public void loadNewGame()
    {
        GameStateController_sc.SetIsTrained(false);
        SceneManager.LoadScene("Game");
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

}
