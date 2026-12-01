using UnityEngine;

public class Player_Controller : MonoBehaviour
{
    float blockDamageReduction = 0.2f;//Oyunu dengelemek için sonradan değiştirilebilir.
     
    private void ProcessAttack(int id)
    {
        AttackInput.attackInput currentAttack = GameStateController_sc.Attacks[id];

        if (currentAttack.spendPower)
        {   
            if(GameStateController_sc.getPlayerPower()==100)
            {
                if (currentAttack.attackId == 4)//idler değiştirilebilir.
                {
                    //Combo attack için gerekli işlemler burada yapılır.
                    //3 rastgele basit attack seç  ve bunlar için ProcessAttack fonksiyonunu çağır.
                    Debug.Log(GameStateController_sc.Attacks[id].attackId);
                    for (int i = 0; i < 3; i++)
                    {
                        int randAttackId = Random.Range(0, 3);
                        ProcessAttack(randAttackId);//Eğer kombo attack için farklı bir sistem kullanılacaksa process attacka girdi olarak kombonun parçası gibi bir bool verilebilir
                    }
                    //Array public ve staticse çalışıyor
                }
                else if (currentAttack.attackId == 5)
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
        /*Enemy's*/ProcessDefence(currentAttack);
    }

    private void ProcessDefence(AttackInput.attackInput currentAttack)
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
            GameStateController_sc.decrementPlayerHealth(currentAttack.attackDamage * blockDamageReduction);

        }
        else
        {
            //Doğrudan yenilen attackın hasar hesaplamaları burada yapılır.
            GameStateController_sc.decrementPlayerHealth(currentAttack.attackDamage);

        }
    }
}
