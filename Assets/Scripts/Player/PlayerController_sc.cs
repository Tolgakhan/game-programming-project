using UnityEngine;

public class Player_Controller : MonoBehaviour
{
    float blockDamageReduction = 0.1f;//Oyunu dengelemek için sonradan değiştirilebilir.


    private void ProcessAttack(AttackInput attackInput)
    {
        //Attackla alakalı işlemler burada yapılır.
        if (attackInput.spendPower)
        {   
            if(getPlayerPower>=attackInput.powerCost)
            {

                
                if (attackInput.Id == 4)//idler değiştirilebilir.
                {
                    //Combo attack için gerekli işlemler burada yapılır.
                    //3 rastgele basit attack seç  ve bunlar için ProcessAttack fonksiyonunu çağır.
                }
                else if (attackInput.attackId == 5)
                {
                    //Heavy attack için gerekli işlemler burada yapılır.
                }
                incrementPlayerPower(-attackInput.powerCost);
            }

        }
        else
        {
            //Normal attacklar için gerekli işlemler burada yapılır.
        }
        /*Enemy's*/ProcessDefence(attackInput);
    }

    private void ProcessDefence(AttackInput attackInput)
    {
        bool didParry = false;
        bool didBlock = false;
        //Parry, Block ve Hasar hesaplamaları burada yapılır.
        if (attackInput.didParry)
        {
            //Parrylenmiş attack'ın işlemleri burada yapılır.
            Debug.Log("Parrylendi!");
        }
        else if (attackInput.didBlock)
        {
            //Blocklanmış attack'ın işlemleri burada yapılır.
            decrementPlayerHealth(attackInput.attackDamage * blockDamageReduction);

        }
        else
        {
            //Doğrudan yenilen attackın hasar hesaplamaları burada yapılır.
            decrementPlayerHealth(attackInput.attackDamage);

        }
    }
}
