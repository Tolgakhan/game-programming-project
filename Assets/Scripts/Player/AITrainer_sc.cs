using UnityEngine;

public class AITrainer_sc : MonoBehaviour
{
    [SerializeField] private Player_Controller playerController;   

    // Update is called once per frame
    void Update()
    {
        if (GameStateController_sc.getGamePhase() == 0) 
        {
            int randAttackId;
            if (GameStateController_sc.getPlayerPower() == GameStateController_sc.GetMaxPower())
            {
                randAttackId = Random.Range(4, 5);
            }
            else
            {
                randAttackId = Random.Range(0, 3);
            }
            playerController.ProcessAttack(randAttackId);



        }


    }
}
