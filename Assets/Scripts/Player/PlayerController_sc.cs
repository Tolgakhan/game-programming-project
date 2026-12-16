using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class Player_Controller : MonoBehaviour
{
    public float powerGainPerNormalAttack = 20f;
    float blockDamageReduction = 0.2f; // Oyunu dengelemek için sonradan değiştirilebilir.
    [SerializeField] private EnemyController_sc enemy;

    // [KORUNDU] Ekip arkadaşlarının parry halkası ve UI güncellemeleri için eklediği referans.
    [SerializeField] private UIController_sc uIController;

    // [DÜZELTME] Hasar, blok, parry ve faz akışını Console'dan takip etmek için Inspector anahtarı eklendi.
    [Header("Debug Ayarları")]
    [SerializeField] private bool enableDamageDebug = true;

    bool defended = false;
    bool failed = false;

    // [DÜZELTME] Rakip AI'ın oyuncu saldırısını bloklayıp bloklamadığını tutan değişken eklendi.
    bool enemyDefended = false;

    // [DÜZELTME] Saldırı spam'ını (isAttacking) ve paralel çift savunma çakışmasını (isDefending) önleyen kilitler.
    bool isAttacking = false;
    bool isDefending = false;

    float elapsed = 0f;
    Vector3 Defence = Vector3.zero;
    AttackInput.attackInput incomingAttack;

    [SerializeField] AnimationAndSound PlayerAnS;
    [SerializeField] AnimationAndSound EnemyAnS;

    private void Start()
    {
        // [DÜZELTME] Inspector'da Enemy referansı unutulursa sessizce çalışmaması için uyarı eklendi.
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
            // [DÜZELTME] Rakip savunma event'i önceden dinlenmiyordu; blok hasar azaltması için abone olundu.
            enemy.OnEnemyDefenceSelected += HandleEnemyDefence;
        }
    }

    private void OnDisable()
    {
        if (enemy != null)
        {
            enemy.OnEnemyAttackSelected -= HandleEnemyAttack;
            enemy.OnEnemyDefenceSelected -= HandleEnemyDefence;
            // [DÜZELTME] Obje kapanırsa AI saldırı kilidinin takılı kalmaması için sıfırlandı.
            enemy.SetEnemyAttackInProgress(false);
        }
    }

    // [DÜZELTME] Console'da [DamageDebug] filtresiyle kolay takip için yardımcı log metodu eklendi.
    private void LogDamage(string message)
    {
        if (enableDamageDebug)
            Debug.Log($"[DamageDebug] {message}");
    }

    // Rakip AI saldırı seçtiğinde otomatik olarak oyuncunun savunma sürecini başlatır
    private void HandleEnemyAttack(AttackInput.attackInput enemyAttack)
    {
        // [DÜZELTME] Zaten bir savunma sürüyorsa veya faz playerDefence değilse gelen 2. saldırıyı yok say.
        if (isDefending || GameStateController_sc.getGamePhase() != GamePhase.gamePhase.playerDefence)
            return;

        // [YENİ] Rakip AI Combo (AttackID 4) seçtiyse 3 vuruşluk ardışık kombo başlat.
        if (enemyAttack.attackId == 4)
        {
            LogDamage("Rakip COMBO saldırısı başlattı -> 3 vuruşluk seri başlıyor!");
            StartCoroutine(ProcessEnemyCombo());
            return;
        }

        LogDamage($"Rakip saldırı başlattı -> AttackID: {enemyAttack.attackId} | Taban Hasar: {enemyAttack.attackDamage}");
        ProcessDefence(enemyAttack.attackId);
    }

    // [YENİ] Rakip AI kombo (AttackID 4) seçtiğinde 0-3 arası rastgele 3 saldırıyı arka arkaya uygular.
    private IEnumerator ProcessEnemyCombo()
    {
        isDefending = true;
        if (enemy != null)
            enemy.SetEnemyAttackInProgress(true);

        for (int i = 0; i < 3; i++)
        {
            // Oyuncu maç ortasında öldüyse komboyu erken bitir
            if (GameStateController_sc.getPlayerHealth() <= GameStateController_sc.GetMinHealth())
                break;

            int randAttackId = UnityEngine.Random.Range(0, 4);
            incomingAttack = GameStateController_sc.Attacks[randAttackId];
            if(EnemyAnS != null)
            {
                StartCoroutine(EnemyAnS.ProcessAttackAnS(incomingAttack.attackId));
            }
            LogDamage($"Rakip COMBO vuruşu ({i + 1}/3) -> AttackID: {incomingAttack.attackId} | Taban Hasar: {incomingAttack.attackDamage}");

            if (uIController != null)
                uIController.ProcessDefence(incomingAttack);

            // Tek vuruşluk savunma penceresini çalıştır (henüz fazı playerAttack'a döndürme)
            yield return StartCoroutine(ExecuteSingleParryWindow(incomingAttack));
        }

        // 3 vuruş da tamamlandığında kilitleri aç ve oyuncu saldırı fazına geç
        isDefending = false;
        if (enemy != null)
            enemy.SetEnemyAttackInProgress(false);

        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);
        if (uIController != null)
        {
            uIController.SwitchPhase();
            uIController.UpdateHealthBar();
            uIController.UpdatePowerBar();
        }
    }

    // [DÜZELTME] Rakip AI savunma seçtiğinde kaydeden callback eklendi.
    private void HandleEnemyDefence()
    {
        enemyDefended = true;
        LogDamage("Rakip AI savunma (Defence) seçti!");
    }

    public void ProcessAttack(int id)
    {
        // [DÜZELTME] Zaten saldırı sürüyorsa veya faz playerAttack değilse buton spam'ını reddet.
        if (isAttacking || GameStateController_sc.getGamePhase() != GamePhase.gamePhase.playerAttack)
        {
            LogDamage($"Oyuncu saldırısı reddedildi -> isAttacking: {isAttacking}, Faz: {GameStateController_sc.getGamePhase()}");
            return;
        }

        AttackInput.attackInput currentAttack = GameStateController_sc.Attacks[id];
        LogDamage($"Oyuncu saldırı başlattı -> AttackID: {currentAttack.attackId} | Taban Hasar: {currentAttack.attackDamage}");
        StartCoroutine(ProcessAttackWait(currentAttack));
    }

    IEnumerator ProcessAttackWait(AttackInput.attackInput currentAttack)
    {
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
                // [DÜZELTME] Sandbox_AI gibi sahnelerde PlayerAnS atanmamışsa NullReferenceException önlendi.
                if (PlayerAnS != null)
                    StartCoroutine(PlayerAnS.ProcessAttackAnS(currentAttack.attackId));
                yield return new WaitForSeconds(currentAttack.speed);
                ApplyDamageToEnemy(currentAttack);
            }
            GameStateController_sc.incrementPlayerPower(-50);
        }
        else
        {
            if (PlayerAnS != null)
                StartCoroutine(PlayerAnS.ProcessAttackAnS(currentAttack.attackId));
            yield return new WaitForSeconds(currentAttack.speed);
            GameStateController_sc.incrementPlayerPower(powerGainPerNormalAttack);
            ApplyDamageToEnemy(currentAttack);
        }

        if (enemy != null)
            enemy.SetIncomingPlayerAttack(false);

        // [DÜZELTME] Saldırı bitti -> nextGamePhase() yerine kesin olarak inBetween fazına geç.
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.inBetween);
        // [KORUNDU + DÜZELTME] Sandbox_AI sahnesinde null hatası vermemesi için null kontrolüyle UI güncellendi.
        if (uIController != null)
        {
            uIController.SwitchPhase();
            uIController.UpdateHealthBar();
            uIController.UpdatePowerBar();
        }

        // [DÜZELTME] Ara bekleme süresi 5f'ten 2f'e çekilerek tur akışı hızlandırıldı.
        yield return new WaitForSeconds(2f);

        // [DÜZELTME] Geçiş bitti -> Sıra kesin olarak AI saldırısına (playerDefence fazına) geçsin.
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerDefence);
        if (uIController != null)
            uIController.SwitchPhase();

        isAttacking = false;
    }

    IEnumerator ProcessCombo()
    {
        AttackInput.attackInput currentComboAttack;
        for (int i = 0; i < 3; i++)
        {
            // [DÜZELTME] Kombonun her vuruşunda rakibin savunması sıfırlanıp ayrı ayrı hasar uygulanır.
            enemyDefended = false;
            int randAttackId = UnityEngine.Random.Range(0, 4);
            currentComboAttack = GameStateController_sc.Attacks[randAttackId];
            if (PlayerAnS != null)
                StartCoroutine(PlayerAnS.ProcessAttackAnS(currentComboAttack.attackId));
            yield return new WaitForSeconds(currentComboAttack.speed);
            ApplyDamageToEnemy(currentComboAttack);
        }
    }

    // [DÜZELTME + YENİ] Rakibe hasar uygulama, Heavy saldırıda dodge (0 hasar) ve blok kontrolü.
    private void ApplyDamageToEnemy(AttackInput.attackInput attack)
    {
        float hpBefore = GameStateController_sc.getEnemyHealth();
        float finalDamage;

        if (enemyDefended)
        {
            if (attack.attackId == 5) // Heavy saldırı savunulduğunda AI dodge atar ve 0 hasar alır
            {
                finalDamage = 0f;
                if (enemy != null) enemy.GiveExternalReward(0.5f); // Başarılı dodge ödülü
                if(EnemyAnS != null)
                {
                    StartCoroutine(EnemyAnS.ProcessDefenceAnS(attack.attackId));
                    EnemyAnS.PlayDefenceSFX(2);
                }
                float hpAfter = GameStateController_sc.getEnemyHealth();
                LogDamage($"RAKİP HEAVY SALDIRIYI DODGELADI | AttackID: {attack.attackId} | Hasar: 0.0 | Rakip HP: {hpBefore:F1} -> {hpAfter:F1}");
            }
            else
            {
                finalDamage = attack.attackDamage * blockDamageReduction;
                GameStateController_sc.decrementEnemyHealth(finalDamage);
                if (enemy != null) enemy.GiveExternalReward(0.5f); // Başarılı savunma ödülü
                if (EnemyAnS != null)
                {
                    StartCoroutine(EnemyAnS.ProcessDefenceAnS(attack.attackId));
                    EnemyAnS.PlayDefenceSFX(0);
                }
                float hpAfter = GameStateController_sc.getEnemyHealth();
                LogDamage($"RAKİP BLOKLADI | AttackID: {attack.attackId} | Hasar: {finalDamage:F1} (Azaltılmış) | Rakip HP: {hpBefore:F1} -> {hpAfter:F1}");
            }
        }
        else
        {
            finalDamage = attack.attackDamage;
            GameStateController_sc.decrementEnemyHealth(finalDamage);
            if (enemy != null) enemy.GiveExternalReward(-0.5f); // Savunamama cezası
            if (EnemyAnS != null)
            {
                StartCoroutine(EnemyAnS.ProcessHurtAnS(UnityEngine.Random.Range(0,3)));
            }
            float hpAfter = GameStateController_sc.getEnemyHealth();
            LogDamage($"RAKİP HASAR ALDI | AttackID: {attack.attackId} | Hasar: {finalDamage:F1} (Tam) | Rakip HP: {hpBefore:F1} -> {hpAfter:F1}");
        }
    }

    // [DÜZELTME] Oyuncunun aldığı tüm hasarları (tam/blok) tek yerden uygulayıp loglayan yardımcı metot.
    private void ApplyDamageToPlayer(float damage, string hitType, int attackId)
    {
        float hpBefore = GameStateController_sc.getPlayerHealth();
        GameStateController_sc.decrementPlayerHealth(damage);
        float hpAfter = GameStateController_sc.getPlayerHealth();

        LogDamage($"OYUNCU {hitType} | AttackID: {attackId} | Hasar: {damage:F1} | Oyuncu HP: {hpBefore:F1} -> {hpAfter:F1}");
    }

    public void ProcessDefence(int id)
    {
        // [DÜZELTME] Zaten bir savunma sürüyorsa veya faz playerDefence değilse ikinci saldırıyı başlatma.
        if (isDefending || GameStateController_sc.getGamePhase() != GamePhase.gamePhase.playerDefence)
            return;

        incomingAttack = GameStateController_sc.Attacks[id];
        StartCoroutine(ProcessParry(incomingAttack));

        if (uIController != null)
            uIController.ProcessDefence(incomingAttack);
    }

    IEnumerator ProcessParry(AttackInput.attackInput currentAttack)
    {
        // [DÜZELTME] Savunma penceresi başladığında hem oyuncu kilidi hem de AI karar kilidi açılır.
        isDefending = true;
        if (enemy != null)
            enemy.SetEnemyAttackInProgress(true);

        yield return StartCoroutine(ExecuteSingleParryWindow(currentAttack));

        // [DÜZELTME] Savunma penceresi bittiğinde kilitleri aç ve kesin olarak oyuncu saldırı fazına dön.
        isDefending = false;
        if (enemy != null)
            enemy.SetEnemyAttackInProgress(false);

        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);
        if (uIController != null)
        {
            uIController.SwitchPhase();
            uIController.UpdateHealthBar();
            uIController.UpdatePowerBar();
        }
    }

    // [YENİ] Hem tekil saldırılarda hem de AI kombosunun her bir vuruşunda ortak kullanılan savunma penceresi.
    private IEnumerator ExecuteSingleParryWindow(AttackInput.attackInput currentAttack)
    {
        elapsed = 0;
        defended = false;
        failed = false;

        if (currentAttack.attackId != 5)
        {
            while (elapsed < currentAttack.speed / 3 || failed)
            {
                if (defended || failed)
                {
                    if (uIController != null) uIController.ExitParry();
                    break;
                }
                elapsed += Time.deltaTime;
                float scale = (currentAttack.speed - elapsed) / currentAttack.speed;
                yield return null;
            }
            while (elapsed < currentAttack.speed || failed)
            {
                if (defended || failed)
                {
                    if (uIController != null) uIController.ExitParry();
                    break;
                }
                elapsed += Time.deltaTime;
                float scale = (currentAttack.speed - elapsed) / currentAttack.speed;
                yield return null;
            }
        }
        else
        {
            while (elapsed < currentAttack.speed || failed)
            {
                if (defended || failed)
                {
                    if (uIController != null) uIController.ExitParry();
                    break;
                }
                elapsed += Time.deltaTime;
                float scale = (currentAttack.speed - elapsed) / currentAttack.speed;
                yield return null;
            }
        }

        if (elapsed > currentAttack.speed) failed = true;

        if (!defended || failed)
        {
            ApplyDamageToPlayer((int)currentAttack.attackDamage, "TAM HASAR ALDI", currentAttack.attackId);
            if (enemy != null) enemy.GiveExternalReward(0.5f); // Başarılı saldırı ödülü
        }
        else
        {
            if (enemy != null) enemy.GiveExternalReward(-0.5f); // Saldırı engellendi cezası
        }
    }

    public void OnDefence(InputValue value)
    {
        Defence = value.Get<Vector3>();
        // [DÜZELTME] Yalnızca aktif bir saldırı/savunma penceresi varken (isDefending) tuş girdisini işle.
        if (GameStateController_sc.getGamePhase() == GamePhase.gamePhase.playerDefence && isDefending)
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
                case 4:
                case 5:
                    if (Defence.z == 1) // K
                    {
                        if (elapsed < incomingAttack.speed)
                        {
                            LogDamage($"OYUNCU PARRY (Özel/Heavy) | AttackID: {incomingAttack.attackId} | Hasar: 0 | Oyuncu HP: {GameStateController_sc.getPlayerHealth():F1}");
                            defended = true;
                            if (PlayerAnS != null)
                                PlayerAnS.PlayDefenceSFX(2);
                        }
                    }
                    break;
            }


            if (uIController != null)
            {
                uIController.UpdatePowerBar();
                uIController.UpdateHealthBar();
            }

            if (!defended)
            {
                failed = true;
                LogDamage($"OYUNCU YANLIŞ TUŞA BASTI | Beklenen AttackID: {incomingAttack.attackId}");
                if (PlayerAnS != null)
                    StartCoroutine(PlayerAnS.ProcessHurtAnS(UnityEngine.Random.Range(0, 3)));
            }
        }
    }

    // [DÜZELTME] Blok ve parry hasar/log mantığı kod tekrarını önlemek için tek yardımcı metotta toplandı.
    private void HandlePlayerBlockOrParry(bool isBlockWindow)
    {
        if (isBlockWindow)
        {
            int blockDmg = (int)(incomingAttack.attackDamage * blockDamageReduction);
            ApplyDamageToPlayer(blockDmg, "BLOKLADI", incomingAttack.attackId);
            if (PlayerAnS != null)
                PlayerAnS.PlayDefenceSFX(0);
        }
        else
        {
            LogDamage($"OYUNCU PARRY YAPTI | AttackID: {incomingAttack.attackId} | Hasar: 0 | Oyuncu HP: {GameStateController_sc.getPlayerHealth():F1}");
            if (PlayerAnS != null)
                PlayerAnS.PlayDefenceSFX(1);
        }

        if (PlayerAnS != null)
            StartCoroutine(PlayerAnS.ProcessDefenceAnS(incomingAttack.attackId));
    }


    public void OnPause()
    {
        if (uIController != null)
            uIController.swapGamePaused();
    }
}