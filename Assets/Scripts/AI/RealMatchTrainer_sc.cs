using UnityEngine;

public class RealMatchTrainer_sc : MonoBehaviour
{
    [Header("Referanslar")]
    public EnemyController_sc enemyController;
    public AITrainer_sc aiTrainer;

    [Header("Hızlandırılmış Eğitim Ayarları")]
    [Tooltip("Oyun zamanını kaç kat hızlandıracağı (Örn: 20 = 20 kat hızlı)")]
    [Range(1f, 50f)]
    public float trainingTimeScale = 20f;

    [Tooltip("Toplam oynatılacak gerçek maç sayısı")]
    public int targetMatches = 60;

    private int completedMatches = 0;
    private int enemyWins = 0;
    private bool isResetting = false;

    private void Start()
    {
        if (enemyController == null)
            enemyController = FindFirstObjectByType<EnemyController_sc>();

        if (aiTrainer == null)
            aiTrainer = FindFirstObjectByType<AITrainer_sc>();

        // Işık'ın eğitim botunu aktif et
        if (aiTrainer != null)
            aiTrainer.SetAITrainerActive(true);

        // Hızlandırılmış zaman ölçeğini başlat
        Time.timeScale = trainingTimeScale;
        GameStateController_sc.setGamePaused(false);

        ResetMatchState();
        Debug.Log($"[RealMatchTrainer] Gerçek oynanış eğitimi başladı ({targetMatches} maç, {trainingTimeScale}x hız)...");
    }

    private void Update()
    {
        if (isResetting || completedMatches >= targetMatches) return;

        bool playerDead = GameStateController_sc.getPlayerHealth() <= GameStateController_sc.GetMinHealth();
        bool enemyDead = GameStateController_sc.getEnemyHealth() <= GameStateController_sc.GetMinHealth();

        if (playerDead || enemyDead)
        {
            isResetting = true;
            completedMatches++;

            if (playerDead) enemyWins++;

            if (completedMatches % 10 == 0 || completedMatches == targetMatches)
            {
                Debug.Log($"[Gerçek Eğitim] Maç: {completedMatches}/{targetMatches} | AI Kazanma: {enemyWins} | Epsilon: {enemyController.Agent.Epsilon:F3}");
            }

            if (completedMatches >= targetMatches)
            {
                FinishTraining();
            }
            else
            {
                ResetMatchState();
                isResetting = false;
            }
        }
    }

    private void ResetMatchState()
    {
        GameStateController_sc.setPlayerHealth(GameStateController_sc.GetMaxHealth());
        GameStateController_sc.setEnemyHealth(GameStateController_sc.GetMaxHealth());
        GameStateController_sc.setPlayerPower(0f);
        GameStateController_sc.setEnemyPower(0f);
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);
    }

    private void FinishTraining()
    {
        Time.timeScale = 1f;
        GameStateController_sc.setGamePaused(true);

        if (enemyController != null)
            enemyController.SaveModelIfAllowed();

        Debug.Log("[RealMatchTrainer] Gerçek oynanış eğitimi tamamlandı ve güncel model kaydedildi!");
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
    }
}