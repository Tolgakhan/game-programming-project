using System;
using System.IO;
using UnityEngine;

public class EnemyController_sc : MonoBehaviour
{
    [Header("Model Ayarları")]
    [Tooltip("True: Eğitilmiş modeli yükler ve günceller. False: Sıfırdan başlar, eğitilmiş dosyanın üzerine YAZMAZ.")]
    public bool isTrainedMode = true;

    [Tooltip("Eğitilmiş modelin dosya adı")]
    public string modelFileName = "enemy_dqn_model.json";

    [Tooltip("Assets/Models içindeki ön eğitimli .json dosyasını buraya sürükleyin")]
    public TextAsset pretrainedModelFile;

    [Header("Saldırı & Karar Ayarları")]
    [Tooltip("Özel saldırıların (attackId 4 ve 5) harcadığı güç miktarı")]
    public float specialAttackPowerCost = 50f;

    [Tooltip("Normal saldırıda rakibin kazandığı güç miktarı")]
    public float powerGainPerNormalAttack = 20f;

    [Tooltip("Yapay zekanın karar alma sıklığı (saniye)")]
    public float decisionInterval = 0.5f;

    public event Action<AttackInput.attackInput> OnEnemyAttackSelected;
    public event Action OnEnemyDefenceSelected;

    public DQNAgent Agent { get; private set; }

    private float decisionTimer;
    private bool isIncomingPlayerAttack = false;

    // [DÜZELTME] Rakip saldırısı sürerken Update()'in 0.5 sn'de bir tekrar karar alıp
    // üst üste saldırı spamlamasını ve boşa güç kasmasını/harcamasını önleyen kilit.
    private bool isEnemyAttackInProgress = false;

    // [DÜZELTME] AI kendi saldırı fazında (playerDefence) üst üste geçersiz hamle seçerse
    // oyunun/eğitimin sonsuz döngüde takılı kalmasını önleyen güvenlik sayacı.
    private int failedAttackAttemptsInDefencePhase = 0;

    private float[] lastState;
    private int lastAction = -1;

    private string ModelFilePath => Path.Combine(Application.persistentDataPath, modelFileName);

    private void Awake()
    {
        Agent = new DQNAgent(inputSize: 7, hiddenSize: 24, outputSize: 7);

        if (isTrainedMode)
        {
            if (Agent.LoadModel(ModelFilePath))
            {
                Debug.Log($"[EnemyController] Güncel eğitilmiş model yüklendi: {ModelFilePath} (Epsilon: {Agent.Epsilon:F3})");
            }
            else if (pretrainedModelFile != null && Agent.LoadModelFromJson(pretrainedModelFile.text))
            {
                Debug.Log($"[EnemyController] Ön eğitimli başlangıç modeli (Models) yüklendi. (Epsilon: {Agent.Epsilon:F3})");
            }
            else
            {
                Debug.LogWarning("[EnemyController] Kayıtlı model bulunamadı, sıfır ağırlıklarla eğitilmeye başlanıyor.");
            }
        }
        else
        {
            Agent.Epsilon = 1.0f;
            Debug.Log("[EnemyController] Eğitilmemiş YZ modu aktif. Eğitilmiş model korunuyor.");
        }
    }

    private void Update()
    {
        // [DÜZELTME] Oyun duraklatıldıysa veya rakibin saldırısı sürüyorsa yeni karar adımına girme.
        if (GameStateController_sc.getGamePaused() || isEnemyAttackInProgress) return;

        if (GameStateController_sc.getEnemyHealth() <= GameStateController_sc.GetMinHealth() ||
            GameStateController_sc.getPlayerHealth() <= GameStateController_sc.GetMinHealth())
            return;

        decisionTimer += Time.deltaTime;
        if (decisionTimer >= decisionInterval)
        {
            decisionTimer = 0f;
            TakeDecisionStep();
        }
    }

    public float[] GetCurrentState()
    {
        float maxHp = Mathf.Max(1f, GameStateController_sc.GetMaxHealth());
        float maxPow = Mathf.Max(1f, GameStateController_sc.GetMaxPower());
        GamePhase.gamePhase phase = GameStateController_sc.getGamePhase();

        return new float[]
        {
            GameStateController_sc.getEnemyHealth() / maxHp,
            GameStateController_sc.getPlayerHealth() / maxHp,
            GameStateController_sc.getEnemyPower() / maxPow,
            isIncomingPlayerAttack ? 1f : 0f,
            phase == GamePhase.gamePhase.playerAttack ? 1f : 0f,
            phase == GamePhase.gamePhase.inBetween ? 1f : 0f,
            phase == GamePhase.gamePhase.playerDefence ? 1f : 0f
        };
    }

    public void TakeDecisionStep()
    {
        float[] currentState = GetCurrentState();
        int action = Agent.SelectAction(currentState);

        lastState = currentState;
        lastAction = action;

        float reward = ExecuteActionAndEvaluateReward(action);
        float[] nextState = GetCurrentState();
        bool isDone = IsMatchOver();

        if (isDone)
        {
            reward += GameStateController_sc.getPlayerHealth() <= GameStateController_sc.GetMinHealth() ? 5.0f : -5.0f;
        }

        Agent.Remember(currentState, action, reward, nextState, isDone);
        Agent.TrainBatch(batchSize: 32);

        if (isDone)
        {
            SaveModelIfAllowed();
        }
    }

    private float ExecuteActionAndEvaluateReward(int action)
    {
        GamePhase.gamePhase currentPhase = GameStateController_sc.getGamePhase();
        bool isDefenceAction = (action == 6);

        if (currentPhase != GamePhase.gamePhase.playerDefence)
        {
            failedAttackAttemptsInDefencePhase = 0;
        }

        if (currentPhase == GamePhase.gamePhase.inBetween)
        {
            return -0.5f;
        }

        if (currentPhase == GamePhase.gamePhase.playerAttack)
        {
            if (isDefenceAction)
            {
                OnEnemyDefenceSelected?.Invoke();
                return isIncomingPlayerAttack ? 1.0f : 0.2f;
            }
            else
            {
                return -1.0f;
            }
        }

        if (currentPhase == GamePhase.gamePhase.playerDefence)
        {
            if (isDefenceAction)
            {
                HandleFailedDefencePhaseAction(action, "Savunma seçti");
                return -0.8f;
            }

            AttackInput.attackInput selectedAttack = GameStateController_sc.Attacks[action];

            if (selectedAttack.spendPower)
            {
                float currentPower = GameStateController_sc.getEnemyPower();
                if (currentPower < specialAttackPowerCost)
                {
                    HandleFailedDefencePhaseAction(action, $"Yetersiz güç ({currentPower:F0})");
                    return -0.7f;
                }

                failedAttackAttemptsInDefencePhase = 0;
                GameStateController_sc.setEnemyPower(currentPower - specialAttackPowerCost);
                OnEnemyAttackSelected?.Invoke(selectedAttack);
                return 1.0f;
            }
            else
            {
                failedAttackAttemptsInDefencePhase = 0;
                GameStateController_sc.incrementEnemyPower(powerGainPerNormalAttack);
                OnEnemyAttackSelected?.Invoke(selectedAttack);
                return 0.6f;
            }
        }

        return 0f;
    }

    // [DÜZELTME] AI kendi saldırı fazında 5 kez üst üste geçersiz hamle seçerse
    // oyunun/eğitimin takılı kalmaması için turu pas geçip playerAttack fazına döner.
    private void HandleFailedDefencePhaseAction(int action, string reason)
    {
        failedAttackAttemptsInDefencePhase++;
        if (failedAttackAttemptsInDefencePhase >= 5)
        {
            failedAttackAttemptsInDefencePhase = 0;
            Debug.LogWarning($"[EnemyController] AI 5 kez geçersiz hamle seçti (Action: {action}, Sebep: {reason}). Tur kilitlenmemesi için playerAttack fazına geçiliyor.");
            GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);
        }
    }

    #region Dış Sistemler İçin Geri Bildirim

    public void SetIncomingPlayerAttack(bool incoming)
    {
        isIncomingPlayerAttack = incoming;
    }

    // [DÜZELTME] Rakip saldırısı / oyuncu savunma penceresi sürerken AI'ın yeni karar almasını kilitler.
    public void SetEnemyAttackInProgress(bool inProgress)
    {
        isEnemyAttackInProgress = inProgress;
        if (inProgress)
        {
            decisionTimer = 0f;
        }
    }

    public void GiveExternalReward(float extraReward)
    {
        if (lastState == null || lastAction < 0) return;

        float[] nextState = GetCurrentState();
        bool isDone = IsMatchOver();

        Agent.Remember(lastState, lastAction, extraReward, nextState, isDone);
        Agent.TrainBatch(batchSize: 16);
    }

    #endregion

    private bool IsMatchOver()
    {
        return GameStateController_sc.getEnemyHealth() <= GameStateController_sc.GetMinHealth() ||
               GameStateController_sc.getPlayerHealth() <= GameStateController_sc.GetMinHealth();
    }

    public void SaveModelIfAllowed()
    {
        Agent.SaveModel(ModelFilePath, isTrainedMode);
    }

    private void OnApplicationQuit()
    {
        SaveModelIfAllowed();
    }
}