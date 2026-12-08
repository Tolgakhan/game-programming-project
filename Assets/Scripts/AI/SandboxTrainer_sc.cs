using System.Collections;
using UnityEngine;

public class SandboxTrainer_sc : MonoBehaviour
{
    [Header("Referanslar")]
    public EnemyController_sc enemyController;

    [Header("Eğitim Ayarları")]
    [Tooltip("Oynatılacak toplam maç (episode) sayısı")]
    public int totalEpisodes = 300;

    [Tooltip("Bir maçta en fazla kaç karar adımı atılsın")]
    public int maxStepsPerEpisode = 60;

    [Tooltip("Kaç maçta bir konsola ilerleme raporu yazılsın")]
    public int logInterval = 25;

    private bool enemyDefendedThisTurn;
    private bool enemyAttackedThisTurn;
    private float lastEnemyAttackDamage;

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
            Debug.LogError("[SandboxTrainer] Sahnede EnemyController_sc bulunamadı!");
            return;
        }

        // Hızlı eğitim sırasında EnemyController'ın Update() zamanlayıcısı karışmasın diye oyunu duraklatılmış tutuyoruz.
        // TakeDecisionStep() doğrudan bizim döngümüzden çağrılacak.
        GameStateController_sc.setGamePaused(true);

        StartCoroutine(RunTrainingRoutine());
    }

    private void HandleEnemyAttack(AttackInput.attackInput attack)
    {
        enemyAttackedThisTurn = true;
        lastEnemyAttackDamage = attack.attackDamage;
    }

    private void HandleEnemyDefence()
    {
        enemyDefendedThisTurn = true;
    }

    private IEnumerator RunTrainingRoutine()
    {
        int wins = 0;
        int validMovesInWindow = 0;
        int totalMovesInWindow = 0;

        Debug.Log($"[SandboxTrainer] Hızlandırılmış eğitim başladı ({totalEpisodes} maç)...");

        for (int ep = 1; ep <= totalEpisodes; ep++)
        {
            ResetMatch();

            for (int step = 0; step < maxStepsPerEpisode; step++)
            {
                if (IsMatchOver()) break;

                enemyDefendedThisTurn = false;
                enemyAttackedThisTurn = false;
                lastEnemyAttackDamage = 0f;

                GamePhase.gamePhase phase = GameStateController_sc.getGamePhase();

                // Oyuncu saldırı fazındaysa %75 ihtimalle saldırı geliyor olsun
                bool incomingAttack = (phase == GamePhase.gamePhase.playerAttack) && (Random.value < 0.75f);
                enemyController.SetIncomingPlayerAttack(incomingAttack);

                // 1. Yapay zeka kararını verdir ve öğrensin
                enemyController.TakeDecisionStep();
                totalMovesInWindow++;

                // 2. Ortam sonucunu simüle et (hasar & ekstra geri bildirim)
                if (phase == GamePhase.gamePhase.playerAttack && incomingAttack)
                {
                    if (enemyDefendedThisTurn)
                    {
                        validMovesInWindow++;
                        // Başarılı savunma: hasar almadı
                        enemyController.GiveExternalReward(0.4f);
                    }
                    else
                    {
                        // Savunamadı: 10 hasar aldı
                        GameStateController_sc.decrementEnemyHealth(10f);
                        enemyController.GiveExternalReward(-0.5f);
                    }
                }
                else if (phase == GamePhase.gamePhase.playerDefence)
                {
                    if (enemyAttackedThisTurn)
                    {
                        validMovesInWindow++;
                        // Basit bot oyuncu %30 ihtimalle bloklasın, %70 hasar yesin
                        if (Random.value > 0.3f)
                        {
                            GameStateController_sc.decrementPlayerHealth(lastEnemyAttackDamage);
                            enemyController.GiveExternalReward(0.5f);
                        }
                    }
                }

                // 3. Bir sonraki faza geç (Kerem'in nextGamePhase metodu)
                GameStateController_sc.nextGamePhase();
            }

            if (GameStateController_sc.getPlayerHealth() <= GameStateController_sc.GetMinHealth())
                wins++;

            // Belirli aralıklarla ilerleme raporu yazdır ve Unity donmasın diye 1 kare bekle
            if (ep % logInterval == 0)
            {
                float validRate = totalMovesInWindow > 0 ? (validMovesInWindow / (float)totalMovesInWindow) * 100f : 0f;
                Debug.Log($"[Eğitim] Maç: {ep}/{totalEpisodes} | Geçerli Hamle Oranı: %{validRate:F1} | Kazanma: {wins}/{logInterval} | Epsilon: {enemyController.Agent.Epsilon:F3}");

                wins = 0;
                validMovesInWindow = 0;
                totalMovesInWindow = 0;
                yield return null;
            }
        }

        enemyController.SaveModelIfAllowed();
        Debug.Log("[SandboxTrainer] Eğitim tamamlandı ve model kaydedildi!");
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