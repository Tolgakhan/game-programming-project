using UnityEngine;

public class Player_Controller : MonoBehaviour
{
    float blockDamageReduction = 0.1f;//Oyunu dengelemek için sonradan değiştirilebilir.
     

    private void ProcessAttack(AttackInput.attackInput attackInput)
    {
        //Attackla alakalı işlemler burada yapılır.
        if (attackInput.spendPower)
        {   
            if(GameStateController_sc.getPlayerPower()==100)
            {

                
                if (attackInput.attackId == 4)//idler değiştirilebilir.
                {
                    //Combo attack için gerekli işlemler burada yapılır.
                    //3 rastgele basit attack seç  ve bunlar için ProcessAttack fonksiyonunu çağır.
                }
                else if (attackInput.attackId == 5)
                {
                    //Heavy attack için gerekli işlemler burada yapılır.
                }
                GameStateController_sc.incrementPlayerPower(-100);
            }

        }
        else
        {
            //Normal attacklar için gerekli işlemler burada yapılır.
        }
        /*Enemy's*/ProcessDefence(attackInput);
    }

    private void ProcessDefence(AttackInput.attackInput attackInput)
    {
        bool didParry = false;
        bool didBlock = false;
        //Parry, Block ve Hasar hesaplamaları burada yapılır.
        if (didParry)
        {
            //Parrylenmiş attack'ın işlemleri burada yapılır.
            Debug.Log("Parrylendi!");
        }
        else if (didBlock)
        {
            //Blocklanmış attack'ın işlemleri burada yapılır.
            GameStateController_sc.decrementPlayerHealth(attackInput.attackDamage * blockDamageReduction);

        }
        else
        {
            //Doğrudan yenilen attackın hasar hesaplamaları burada yapılır.
            GameStateController_sc.decrementPlayerHealth(attackInput.attackDamage);

        }
    }
}
