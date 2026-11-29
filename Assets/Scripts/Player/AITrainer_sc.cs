using UnityEngine;

public class AITrainer_sc : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    // Update is called once per frame
    void Update()
    {
        if (GameStateController_sc.getGamePhase() == 0) 
        {
            //Saldırı yap

            GameStateController_sc.nextGamePhase();

            Debug.Log("Next phase");


        }


    }
}
