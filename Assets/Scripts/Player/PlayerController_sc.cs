using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class Player_Controller : MonoBehaviour
{
    float blockDamageReduction = 0.2f; // Oyunu dengelemek için sonradan değiştirilebilir.
    [SerializeField] private EnemyController_sc enemy;

    [Header("Debug Ayarları")]
    [SerializeField] private bool enableDamageDebug = true;

    bool defended = false;
    bool failed = false;
    bool enemyDefended = false;
    bool isAttacking = false;
    float elapsed = 0f;
    Vector3 Defence = Vector3.zero;
    AttackInput.attackInput incomingAttack;
    [SerializeField] UIController_sc uIController;
    private void Start()
    {
        if (enemy == null)
        {
            Debug.LogWarning("[DamageDebug] Player_Controller üzerinde 'Enemy' referansı atanmamış! Rakip savunma ve ödül/ceza bildirimleri çalışmaz.");
        }
    }
    private void OnEnable()
    {
        if (enemy != null)
        {
            enemy.OnEnemyAttackSelected += HandleEnemyAttack;
            enemy.OnEnemyDefenceSelected += HandleEnemyDefence;
        }
    }
    private void OnDisable()
    {
        if (enemy != null)
        {
            enemy.OnEnemyAttackSelected -= HandleEnemyAttack;
            enemy.OnEnemyDefenceSelected -= HandleEnemyDefence;
        }
    }
    private void LogDamage(string message)
    {
        if (enableDamageDebug)
            Debug.Log($"[DamageDebug] {message}");
    }


    // Rakip AI saldırı seçtiğinde otomatik olarak oyuncunun savunma sürecini başlatır
    private void HandleEnemyAttack(AttackInput.attackInput enemyAttack)
    {
        LogDamage($"Rakip saldırı başlattı -> AttackID: {enemyAttack.attackId} | Taban Hasar: {enemyAttack.attackDamage}");
        ProcessDefence(enemyAttack.attackId);
    }
    // Rakip AI savunma seçtiğinde kaydeder
    private void HandleEnemyDefence()
    {
        enemyDefended = true;
        LogDamage("Rakip AI savunma (Defence) seçti!");
    }
    public void ProcessAttack(int id)
    {
        if (isAttacking || GameStateController_sc.getGamePhase() != GamePhase.gamePhase.playerAttack)
        {
            LogDamage($"Oyuncu saldırısı reddedildi -> isAttacking: {isAttacking}, Faz: {GameStateController_sc.getGamePhase()}");
            return;
        }
        AttackInput.attackInput currentAttack = GameStateController_sc.Attacks[id];
        LogDamage($"Oyuncu saldırı başlattı -> AttackID: {currentAttack.attackId} | Taban Hasar: {currentAttack.attackDamage}");
        GameStateController_sc.nextGamePhase();
        uIController.SwitchPhase();
        StartCoroutine(ProcessAttackWait(currentAttack));
    }

    IEnumerator ProcessAttackWait(AttackInput.attackInput currentAttack)
    {
        Debug.Log(currentAttack.attackId);
        isAttacking = true;
        enemyDefended = false;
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
                ApplyDamageToEnemy(currentAttack);
            }
            GameStateController_sc.incrementPlayerPower(-50);
        }
        else
        {
            yield return new WaitForSeconds(currentAttack.speed);
            ApplyDamageToEnemy(currentAttack);
        }

        if (enemy != null)
            enemy.SetIncomingPlayerAttack(false);
        // Saldırı bitti -> inBetween (geçiş) fazına geç
        GameStateController_sc.nextGamePhase();

        yield return new WaitForSeconds(5f);
        // Oyuncu saldırısı tamamlandı -> Sıra AI saldırısına (playerDefence fazına) geçsin
        GameStateController_sc.nextGamePhase();
        uIController.SwitchPhase();
        uIController.UpdateHealthBar();
        isAttacking = false;
    }

    IEnumerator ProcessCombo()
    {
        AttackInput.attackInput currentComboAttack;
        for (int i = 0; i < 3; i++)
        {
            enemyDefended = false;
            int randAttackId = UnityEngine.Random.Range(0, 4);
            currentComboAttack = GameStateController_sc.Attacks[randAttackId];
            yield return new WaitForSeconds(currentComboAttack.speed);
            ApplyDamageToEnemy(currentComboAttack);
        }
    }
    private void ApplyDamageToEnemy(AttackInput.attackInput attack)
    {
        float hpBefore = GameStateController_sc.getEnemyHealth();
        float finalDamage;

        if (enemyDefended)
        {
            finalDamage = attack.attackDamage * blockDamageReduction;
            GameStateController_sc.decrementEnemyHealth(finalDamage);
            if (enemy != null) enemy.GiveExternalReward(0.5f);

            float hpAfter = GameStateController_sc.getEnemyHealth();
            LogDamage($"RAKİP BLOKLADI | AttackID: {attack.attackId} | Hasar: {finalDamage:F1} (Azaltılmış) | Rakip HP: {hpBefore:F1} -> {hpAfter:F1}");
        }
        else
        {
            finalDamage = attack.attackDamage;
            GameStateController_sc.decrementEnemyHealth(finalDamage);
            if (enemy != null) enemy.GiveExternalReward(-0.5f);

            float hpAfter = GameStateController_sc.getEnemyHealth();
            LogDamage($"RAKİP HASAR ALDI | AttackID: {attack.attackId} | Hasar: {finalDamage:F1} (Tam) | Rakip HP: {hpBefore:F1} -> {hpAfter:F1}");
        }
    }
    private void ApplyDamageToPlayer(float damage, string hitType, int attackId)
    {
        float hpBefore = GameStateController_sc.getPlayerHealth();
        GameStateController_sc.decrementPlayerHealth(damage);
        float hpAfter = GameStateController_sc.getPlayerHealth();

        LogDamage($"OYUNCU {hitType} | AttackID: {attackId} | Hasar: {damage:F1} | Oyuncu HP: {hpBefore:F1} -> {hpAfter:F1}");
    }
    bool attackThisTurn = false;
    public void ProcessDefence(int id)
    {
        if (attackThisTurn) return;
        attackThisTurn = true;
        incomingAttack = GameStateController_sc.Attacks[id];
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerDefence);
        StartCoroutine(ProcessParry(incomingAttack));
        uIController.ProcessDefence(incomingAttack);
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
                if (defended || failed) { uIController.ExitParry(); break; }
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
                if (defended || failed) { uIController.ExitParry(); break; }
                elapsed += Time.deltaTime;
                float scale = (currentAttack.speed - elapsed) / currentAttack.speed;
                yield return null;
            }
        }

        if (elapsed > currentAttack.speed) failed = true;
        if (!defended || failed)
        {
            ApplyDamageToPlayer((int)currentAttack.attackDamage, "TAM HASAR ALDI", currentAttack.attackId);
            if (enemy != null) enemy.GiveExternalReward(0.5f);
        }
        else
        {
            // Oyuncu saldırıyı parry/block ile savuşturdu -> AI'a ceza ver
            if (enemy != null) enemy.GiveExternalReward(-0.5f);
        }
        GameStateController_sc.nextGamePhase();
        uIController.SwitchPhase();
        attackThisTurn = false;
    }

    public void OnDefence(InputValue value)
    {
        Defence = value.Get<Vector3>();
        if (GameStateController_sc.getGamePhase() == GamePhase.gamePhase.playerDefence)
        {
            if (Defence == Vector3.zero) return;
            bool isBlockWindow = elapsed >= incomingAttack.speed / 3 && elapsed < incomingAttack.speed;
            switch (incomingAttack.attackId)
            {
                case 0:
                    if (Defence.y == 1) // W
                    {
                        HandlePlayerBlockOrParry(isBlockWindow);
                        defended = true;
                    }
                    break;
                case 1:
                    if (Defence.x == -1) // A
                    {
                        HandlePlayerBlockOrParry(isBlockWindow);
                        defended = true;
                    }
                    break;
                case 2:
                    if (Defence.y == -1) // S
                    {
                        HandlePlayerBlockOrParry(isBlockWindow);
                        defended = true;
                    }
                    break;
                case 3:
                    if (Defence.x == 1) // D
                    {
                        HandlePlayerBlockOrParry(isBlockWindow);
                        defended = true;
                    }
                    break;
                case 5:
                    if (Defence.z == 1) // K
                    {
                        if (elapsed < incomingAttack.speed)
                        {
                            LogDamage($"OYUNCU PARRY (Heavy) | AttackID: {incomingAttack.attackId} | Hasar: 0 | Oyuncu HP: {GameStateController_sc.getPlayerHealth():F1}");
                            defended = true;
                        }
                    }
                    break;
            }
            uIController.UpdatePowerBar();
            uIController.UpdateHealthBar();
            if (!defended)
            {
                failed = true;
                LogDamage($"OYUNCU YANLIŞ TUŞA BASTI | Beklenen AttackID: {incomingAttack.attackId}");
            }
        }
    }

    private void HandlePlayerBlockOrParry(bool isBlockWindow)
    {
        if (isBlockWindow)
        {
            int blockDmg = (int)(incomingAttack.attackDamage * blockDamageReduction);
            ApplyDamageToPlayer(blockDmg, "BLOKLADI", incomingAttack.attackId);
        }
        else
        {
            LogDamage($"OYUNCU PARRY YAPTI | AttackID: {incomingAttack.attackId} | Hasar: 0 | Oyuncu HP: {GameStateController_sc.getPlayerHealth():F1}");
        }
    }


    public void OnPause()
    {
       uIController.swapGamePaused();
    }
}