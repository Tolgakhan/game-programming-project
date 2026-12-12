using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Burst.CompilerServices;
using UnityEngine;
using UnityEngine.InputSystem;


public class Player_Controller : MonoBehaviour
{

    float blockDamageReduction = 0.2f;//Oyunu dengelemek için sonradan değiştirilebilir.
                                      //[SerializeField] private EnemyController_sc enemy;

    public void ProcessAttack(int id)
    {
        AttackInput.attackInput currentAttack = GameStateController_sc.Attacks[id];
        GameStateController_sc.nextGamePhase();
        StartCoroutine(ProcessAttackWait(currentAttack));

    }
    IEnumerator ProcessAttackWait(AttackInput.attackInput currentAttack)
    {

        if (currentAttack.spendPower)
        {
            if (GameStateController_sc.getPlayerPower() >= 50)

            {
                if (GameStateController_sc.getPlayerPower() >= 50)
                {
                    if (currentAttack.attackId == 4)//idler değiştirilebilir.
                    {
                        //Combo attack için gerekli işlemler burada yapılır.
                        //3 rastgele basit attack seç  ve bunlar için ProcessAttack fonksiyonunu çağır.
                        StartCoroutine(ProcessCombo());

                    }
                    else if (currentAttack.attackId == 5)
                    {
                        //Heavy attack için gerekli işlemler burada yapılır.
                    }
                    GameStateController_sc.incrementPlayerPower(-50);

                }

            }
        }
        else
        {
            yield return new WaitForSeconds(currentAttack.speed);
        }
        yield return new WaitForSeconds(5f);

        /*Enemy's*/
        ProcessDefence(currentAttack.attackId);
        //enemy.SetIncomingPlayerAttack(true);
    }
    IEnumerator ProcessCombo()
        {
            AttackInput.attackInput currentComboAttack;
            for (int i = 0; i < 3; i++)
            {
                int randAttackId = UnityEngine.Random.Range(0, 4);
                currentComboAttack = GameStateController_sc.Attacks[randAttackId];
                /*Enemy's*/
                ProcessDefence(currentComboAttack.attackId);
                //enemy.SetIncomingPlayerAttack(true);
                yield return new WaitForSeconds(currentComboAttack.speed);
            }

        }

    bool defended = false;
    bool failed = false;
    float elapsed = 0f;
    Vector3 Defence = Vector3.zero;
    AttackInput.attackInput incomingAttack;
    public void ProcessDefence(int id)
    {

        incomingAttack = GameStateController_sc.Attacks[id];
        StartCoroutine(ProcessParry(incomingAttack));

    }
    IEnumerator ProcessParry(AttackInput.attackInput currentAttack)
    {

        elapsed = 0;
        defended = false;
        failed = false;
        if (currentAttack.attackId != 5)
        {
            while (elapsed < currentAttack.speed / 3 || failed)
            {
                if (defended || failed) break;
                elapsed += Time.deltaTime;
                float scale = (currentAttack.speed - elapsed) / currentAttack.speed;
                yield return null;
            }
            while (elapsed < currentAttack.speed || failed)
            {
                if (defended || failed) break;
                elapsed += Time.deltaTime;
                float scale = (currentAttack.speed - elapsed) / currentAttack.speed;

                yield return null;
            }
        }
        else
        {
            while (elapsed < currentAttack.speed || failed)
            {
                if (defended || failed) break;
                elapsed += Time.deltaTime;
                float scale = (currentAttack.speed - elapsed) / currentAttack.speed;
                yield return null;
            }
        }
        if (!defended || failed) GameStateController_sc.decrementPlayerHealth((int)currentAttack.attackDamage);
    }
    public void OnDefence(InputValue value)
    {

        Defence = value.Get<Vector3>();
        if (GameStateController_sc.getGamePhase() == GamePhase.gamePhase.playerDefence)
        {

            if (Defence == Vector3.zero) return;

            switch (incomingAttack.attackId)
            {

                case 0:
                    if (Defence.y == 1)
                    {
                        if (elapsed < incomingAttack.speed / 3)
                        {

                        }
                        else if (elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.decrementPlayerHealth((int)incomingAttack.attackDamage*blockDamageReduction);

                        }
                        defended = true;
                    }
                    break;
                case 1:
                    if (Defence.x == -1)
                    {
                        if (elapsed < incomingAttack.speed / 3)
                        {

                        }
                        else if (elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.decrementPlayerHealth((int)incomingAttack.attackDamage * blockDamageReduction);

                        }
                        defended = true;
                    }
                    break;
                case 2:
                    if (Defence.y == -1)
                    {
                        if (elapsed < incomingAttack.speed / 3)
                        {


                        }
                        else if (elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.decrementPlayerHealth((int)incomingAttack.attackDamage * blockDamageReduction);

                        }
                        defended = true;
                    }
                    break;
                case 3:
                    if (Defence.x == 1)
                    {
                        if (elapsed < incomingAttack.speed / 3)
                        {

                        }
                        else if (elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.decrementPlayerHealth((int)incomingAttack.attackDamage*blockDamageReduction);

                        }
                        defended = true;
                    }
                    break;
                case 5:
                    if (Defence.z == 1)
                    {

                        if (elapsed < incomingAttack.speed)
                        {

                        }
                        defended = true;
                    }
                    break;
            }
            if (!defended)
            {
                failed = true;

            }
        }
    } 
}
