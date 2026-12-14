using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player_Controller : MonoBehaviour
{
    float blockDamageReduction = 0.2f; // Oyunu dengelemek için sonradan değiştirilebilir.
    [SerializeField] private EnemyController_sc enemy;
    bool defended = false;
    bool failed = false;
    float elapsed = 0f;
    Vector3 Defence = Vector3.zero;
    AttackInput.attackInput incomingAttack;

    private void OnEnable()
    {
        if (enemy != null)
        {
            enemy.OnEnemyAttackSelected += HandleEnemyAttack;
        }
    }

    private void OnDisable()
    {
        if (enemy != null)
        {
            enemy.OnEnemyAttackSelected -= HandleEnemyAttack;
        }
    }

    // Rakip AI saldırı seçtiğinde otomatik olarak oyuncunun savunma sürecini başlatır
    private void HandleEnemyAttack(AttackInput.attackInput enemyAttack)
    {
        ProcessDefence(enemyAttack.attackId);
    }
    public void ProcessAttack(int id)
    {
        AttackInput.attackInput currentAttack = GameStateController_sc.Attacks[id];
        GameStateController_sc.nextGamePhase();
        StartCoroutine(ProcessAttackWait(currentAttack));
    }

    IEnumerator ProcessAttackWait(AttackInput.attackInput currentAttack)
    {
        if (enemy != null)
            enemy.SetIncomingPlayerAttack(true);

        if (currentAttack.spendPower && GameStateController_sc.getPlayerPower() >= 50)
        {
            if (currentAttack.attackId == 4) // Combo attack
            {
                yield return StartCoroutine(ProcessCombo());
            }
            else if (currentAttack.attackId == 5) // Heavy attack
            {
                yield return new WaitForSeconds(currentAttack.speed);
            }
            GameStateController_sc.incrementPlayerPower(-50);
        }
        else
        {
            yield return new WaitForSeconds(currentAttack.speed);
        }

        if (enemy != null)
            enemy.SetIncomingPlayerAttack(false);

        yield return new WaitForSeconds(5f);
        // Oyuncu saldırısı tamamlandı -> Sıra AI saldırısına (playerDefence fazına) geçsin
        GameStateController_sc.nextGamePhase();
        enemy.SetIncomingPlayerAttack(true);
    }

    IEnumerator ProcessCombo()
    {
        AttackInput.attackInput currentComboAttack;
        for (int i = 0; i < 3; i++)
        {
            int randAttackId = UnityEngine.Random.Range(0, 4);
            currentComboAttack = GameStateController_sc.Attacks[randAttackId];
            yield return new WaitForSeconds(currentComboAttack.speed);
        }
    }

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

        while (elapsed < currentAttack.speed || failed)
        {
            if (defended || failed) break;
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (!defended || failed)
        {
            GameStateController_sc.decrementPlayerHealth((int)currentAttack.attackDamage);
            // Rakibin saldırısı başarılı oldu -> AI'a ödül ver
            if (enemy != null) enemy.GiveExternalReward(0.5f);
        }
        else
        {
            // Oyuncu saldırıyı parry/block ile savuşturdu -> AI'a ceza ver
            if (enemy != null) enemy.GiveExternalReward(-0.5f);

        }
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
                    if (Defence.y == 1)//W
                    {
                        if (elapsed >= incomingAttack.speed / 3 && elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.incrementPlayerPower(20);
                        }
                        else if (elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.decrementPlayerHealth((int)incomingAttack.attackDamage*blockDamageReduction);
                        }
                        defended = true;
                    }
                    break;
                case 1:
                    if (Defence.x == -1)//A
                    {
                        if (elapsed >= incomingAttack.speed / 3 && elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.incrementPlayerPower(20);
                        }
                        else if (elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.decrementPlayerHealth((int)incomingAttack.attackDamage * blockDamageReduction);

                        }
                        defended = true;
                    }
                    break;
                case 2:
                    if (Defence.y == -1) // S
                    {
                        if (elapsed >= incomingAttack.speed / 3 && elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.incrementPlayerPower(20);

                        }
                        else if (elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.decrementPlayerHealth((int)incomingAttack.attackDamage * blockDamageReduction);
                            Debug.Log("Block");
                        }
                        defended = true;
                    }
                    break;
                case 3:
                    if (Defence.x == 1) // D
                    {
                        if (elapsed >= incomingAttack.speed / 3 && elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.incrementPlayerPower(20);
                        }
                        else if (elapsed < incomingAttack.speed)
                        {
                            GameStateController_sc.decrementPlayerHealth((int)incomingAttack.attackDamage*blockDamageReduction);

                        }
                        defended = true;
                    }
                    break;
                case 5:
                    if (Defence.z == 1) // K
                    {
                        if (elapsed < incomingAttack.speed)
                        {
                            defended = true;
                        }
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