using UnityEngine;

public class AITrainer_sc : MonoBehaviour
{
    [SerializeField] private Player_Controller playerController;
    bool isAITrainerActive = false;
    //AI trainer kodunu bulunduran objeyi aktif/deaktif etmekte çözüm olabilir.

    // Update is called once per frame
    void Update()
    {
        if (isAITrainerActive)
        {
            if (GameStateController_sc.getGamePhase() == 0)
            {
                int randAttackId;
                if (GameStateController_sc.getPlayerPower() >= 50)
                {
                    randAttackId = Random.Range(4, 6);
                }
                else
                {
                    randAttackId = Random.Range(0, 4);
                }
                playerController.ProcessAttack(randAttackId);

            }
        }


    }
    public void SetAITrainerActive(bool isActive)
    {
        isAITrainerActive = isActive;
    }
}
