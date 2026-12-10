using UnityEngine;

public class Player_Controller : MonoBehaviour
{
    float blockDamageReduction = 0.2f;//Oyunu dengelemek için sonradan değiştirilebilir.
    //[SerializeField] private EnemyController_sc enemy;

    public void ProcessAttack(int id)
    {
        AttackInput.attackInput currentAttack = GameStateController_sc.Attacks[id];

        if (currentAttack.spendPower)
        {   
            if(GameStateController_sc.getPlayerPower()>=50)

            {
                if (currentAttack.attackId == 4)//idler değiştirilebilir.
                {
                    //Combo attack için gerekli işlemler burada yapılır.
                    //3 rastgele basit attack seç  ve bunlar için ProcessAttack fonksiyonunu çağır.
                    ProcessCombo();

                }
                else if (currentAttack.attackId == 5)
                {
                    //Heavy attack için gerekli işlemler burada yapılır.
                }
                GameStateController_sc.incrementPlayerPower(-50);

            }

        }
        else
        {
            //Normal attacklar için gerekli işlemler burada yapılır.
        }
        /*Enemy's*/ProcessDefence(currentAttack);
        //enemy.SetIncomingPlayerAttack(true);

    }
    public void ProcessCombo()
    {
        AttackInput.attackInput currentComboAttack;
        for (int i = 0; i < 3; i++)
        {
            int randAttackId = Random.Range(0, 3);
            currentComboAttack = GameStateController_sc.Attacks[randAttackId];
            /*Enemy's*/ProcessDefence(currentComboAttack);
            //enemy.SetIncomingPlayerAttack(true);
        }

    }

    public void ProcessDefence(AttackInput.attackInput currentAttack)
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
