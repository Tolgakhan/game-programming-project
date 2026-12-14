using System.Collections;
using UnityEngine;

public class SelfPlayTrainer_sc : MonoBehaviour
{
    [Header("Referanslar")]
    public EnemyController_sc enemyController;

    [Header("Self-Play Eğitim Ayarları")]
    [Tooltip("Oynatılacak toplam self-play maç sayısı")]
    public int totalEpisodes = 500;

    [Tooltip("Bir maçtaki maksimum tur adımı")]
    public int maxStepsPerEpisode = 80;

    [Tooltip("Kaç maçta bir konsola ilerleme raporu yazılsın")]
    public int logInterval = 50;

    [Tooltip("Rakip saldırıyı karşı tarafın bloklama/parry ihtimali (0-1)")]
    [Range(0f, 1f)]
    public float parrySuccessChance = 0.35f;

    private bool enemyDefendedThisTurn;
    private bool enemyAttackedThisTurn;
    private AttackInput.attackInput lastEnemyAttack;

    private void OnEnable()
    {
        if (enemyController != null)
        {
            enemyController.OnEnemyAttackSelected += HandleEnemyAttack;
            enemyController.OnEnemyDefenceSelected += HandleEnemyDefence;
        }
    }

    private void OnDisable()
    {
        if (enemyController != null)
        {
            enemyController.OnEnemyAttackSelected -= HandleEnemyAttack;
            enemyController.OnEnemyDefenceSelected -= HandleEnemyDefence;
        }
    }

    private void Start()
    {
        if (enemyController == null)
            enemyController = FindFirstObjectByType<EnemyController_sc>();

        if (enemyController == null)
        {
            Debug.LogError("[SelfPlayTrainer] Sahnede EnemyController_sc bulunamadı!");
            return;
        }

        // Hızlı eğitim sırasında Update() zamanlayıcısı karışmasın
        GameStateController_sc.setGamePaused(true);
        StartCoroutine(RunSelfPlayRoutine());
    }

    private void HandleEnemyAttack(AttackInput.attackInput attack)
    {
        enemyAttackedThisTurn = true;
        lastEnemyAttack = attack;
    }

    private void HandleEnemyDefence()
    {
        enemyDefendedThisTurn = true;
    }

    private IEnumerator RunSelfPlayRoutine()
    {
        int enemyWins = 0;
        int playerWins = 0;
        DQNAgent sharedBrain = enemyController.Agent;

        Debug.Log($"[SelfPlayTrainer] Simetrik Self-Play eğitimi başladı ({totalEpisodes} maç)...");

        for (int ep = 1; ep <= totalEpisodes; ep++)
        {
            ResetMatch();

            for (int step = 0; step < maxStepsPerEpisode; step++)
            {
                if (IsMatchOver()) break;

                GamePhase.gamePhase phase = GameStateController_sc.getGamePhase();

                if (phase == GamePhase.gamePhase.playerAttack)
                {
                    // --- AŞAMA 1: OYUNCU (AYNA BEYİN) SALDIRIYOR, RAKİP (ANA BEYİN) SAVUNUYOR ---
                    float[] mirroredAttackState = BuildMirroredState(incomingAttack: false);
                    int playerAction = sharedBrain.SelectAction(mirroredAttackState);

                    float playerReward = ExecuteMirroredAttack(playerAction, out bool playerDidAttack, out AttackInput.attackInput playerAtk);
                    float[] nextMirroredState = BuildMirroredState(incomingAttack: false);

                    // Rakip tarafı kararını veriyor
                    enemyDefendedThisTurn = false;
                    enemyAttackedThisTurn = false;
                    enemyController.SetIncomingPlayerAttack(playerDidAttack);
                    enemyController.TakeDecisionStep();

                    if (playerDidAttack)
                    {
                        if (enemyDefendedThisTurn && Random.value < (1f - parrySuccessChance))
                        {
                            // Rakip savundu -> Rakibe ödül, saldıran tarafa ceza
                            enemyController.GiveExternalReward(0.5f);
                            playerReward -= 0.4f;
                        }
                        else
                        {
                            // Saldırı isabet etti -> Rakip gerçek saldırı hasarı kadar can kaybeder
                            float dmg = playerAtk.attackDamage > 0 ? playerAtk.attackDamage : 10f;
                            GameStateController_sc.decrementEnemyHealth(dmg);
                            enemyController.GiveExternalReward(-0.6f);
                            playerReward += 0.6f;
                        }
                    }

                    bool doneAfterPlayerTurn = IsMatchOver();
                    if (doneAfterPlayerTurn)
                    {
                        playerReward += GameStateController_sc.getEnemyHealth() <= GameStateController_sc.GetMinHealth() ? 5.0f : -5.0f;
                    }

                    // Oyuncu (Ayna) deneyimini de ortak beyne kaydet
                    sharedBrain.Remember(mirroredAttackState, playerAction, playerReward, nextMirroredState, doneAfterPlayerTurn);
                    sharedBrain.TrainBatch(batchSize: 32);
                }
                else if (phase == GamePhase.gamePhase.playerDefence)
                {
                    // --- AŞAMA 2: RAKİP (ANA BEYİN) SALDIRIYOR, OYUNCU (AYNA BEYİN) SAVUNUYOR ---
                    enemyDefendedThisTurn = false;
                    enemyAttackedThisTurn = false;
                    enemyController.SetIncomingPlayerAttack(false);

                    enemyController.TakeDecisionStep();

                    float[] mirroredDefState = BuildMirroredState(incomingAttack: enemyAttackedThisTurn);
                    int playerDefAction = sharedBrain.SelectAction(mirroredDefState);
                    float playerDefReward = (playerDefAction == 6) ? (enemyAttackedThisTurn ? 1.0f : 0.2f) : -1.0f;

                    if (enemyAttackedThisTurn)
                    {
                        bool playerBlocked = (playerDefAction == 6) && (Random.value < (1f - parrySuccessChance));
                        if (playerBlocked)
                        {
                            enemyController.GiveExternalReward(-0.5f);
                            playerDefReward += 0.5f;
                        }
                        else
                        {
                            float dmg = lastEnemyAttack.attackDamage > 0 ? lastEnemyAttack.attackDamage : 10f;
                            GameStateController_sc.decrementPlayerHealth(dmg);
                            enemyController.GiveExternalReward(0.6f);
                            playerDefReward -= 0.6f;
                        }
                    }

                    float[] nextMirroredDefState = BuildMirroredState(incomingAttack: false);
                    bool doneAfterEnemyTurn = IsMatchOver();
                    if (doneAfterEnemyTurn)
                    {
                        playerDefReward += GameStateController_sc.getEnemyHealth() <= GameStateController_sc.GetMinHealth() ? 5.0f : -5.0f;
                    }

                    sharedBrain.Remember(mirroredDefState, playerDefAction, playerDefReward, nextMirroredDefState, doneAfterEnemyTurn);
                    sharedBrain.TrainBatch(batchSize: 32);
                }
                else
                {
                    // inBetween fazı
                    enemyController.SetIncomingPlayerAttack(false);
                    enemyController.TakeDecisionStep();
                }

                GameStateController_sc.nextGamePhase();
            }

            if (GameStateController_sc.getPlayerHealth() <= GameStateController_sc.GetMinHealth())
                enemyWins++;
            else if (GameStateController_sc.getEnemyHealth() <= GameStateController_sc.GetMinHealth())
                playerWins++;

            if (ep % logInterval == 0)
            {
                Debug.Log($"[Self-Play] Maç: {ep}/{totalEpisodes} | Rakip Win: {enemyWins} | Oyuncu(Ayna) Win: {playerWins} | Epsilon: {sharedBrain.Epsilon:F3}");
                enemyWins = 0;
                playerWins = 0;
                yield return null;
            }
        }

        enemyController.SaveModelIfAllowed();
        Debug.Log("[SelfPlayTrainer] Self-Play eğitimi tamamlandı ve model kaydedildi!");
    }

    /// <summary>
    /// Oyuncu tarafı için simetrik (ters çevrilmiş) 7 elemanlı durum vektörü üretir.
    /// </summary>
    private float[] BuildMirroredState(bool incomingAttack)
    {
        float maxHp = Mathf.Max(1f, GameStateController_sc.GetMaxHealth());
        float maxPow = Mathf.Max(1f, GameStateController_sc.GetMaxPower());
        GamePhase.gamePhase phase = GameStateController_sc.getGamePhase();

        return new float[]
        {
            GameStateController_sc.getPlayerHealth() / maxHp,                // Kendi canı (Player)
            GameStateController_sc.getEnemyHealth() / maxHp,                 // Karşı tarafın canı (Enemy)
            GameStateController_sc.getPlayerPower() / maxPow,                // Kendi gücü (PlayerPower)
            incomingAttack ? 1f : 0f,                                        // Gelen saldırı var mı?
            phase == GamePhase.gamePhase.playerDefence ? 1f : 0f,            // Savunma fazı (terslenmiş)
            phase == GamePhase.gamePhase.inBetween ? 1f : 0f,                // Geçiş fazı
            phase == GamePhase.gamePhase.playerAttack ? 1f : 0f              // Saldırı fazı (terslenmiş)
        };
    }

    /// <summary>
    /// Oyuncu (Ayna beyin) saldırı aksiyonunu gerçek AttackInput kurallarıyla uygular.
    /// </summary>
    private float ExecuteMirroredAttack(int action, out bool didAttack, out AttackInput.attackInput chosenAttack)
    {
        didAttack = false;
        chosenAttack = default;

        if (action == 6) return -0.8f; // Saldırı sırasında savunma seçti -> Ceza

        chosenAttack = GameStateController_sc.Attacks[action];
        if (chosenAttack.spendPower)
        {
            float pPow = GameStateController_sc.getPlayerPower();
            if (pPow < enemyController.specialAttackPowerCost)
                return -0.7f; // Yetersiz güç cezası

            GameStateController_sc.setPlayerPower(pPow - enemyController.specialAttackPowerCost);
            didAttack = true;
            return 1.0f;
        }
        else
        {
            GameStateController_sc.incrementPlayerPower(enemyController.powerGainPerNormalAttack);
            didAttack = true;
            return 0.6f;
        }
    }

    private void ResetMatch()
    {
        GameStateController_sc.setPlayerHealth(GameStateController_sc.GetMaxHealth());
        GameStateController_sc.setEnemyHealth(GameStateController_sc.GetMaxHealth());
        GameStateController_sc.setPlayerPower(0f);
        GameStateController_sc.setEnemyPower(0f);
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);
    }

    private bool IsMatchOver()
    {
        return GameStateController_sc.getPlayerHealth() <= GameStateController_sc.GetMinHealth() ||
               GameStateController_sc.getEnemyHealth() <= GameStateController_sc.GetMinHealth();
    }
}