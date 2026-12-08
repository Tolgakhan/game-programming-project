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

    // Diğer ekip arkadaşlarının (Işık & Kerem) dinleyebileceği olaylar
    public event Action<AttackInput.attackInput> OnEnemyAttackSelected;
    public event Action OnEnemyDefenceSelected;

    public DQNAgent Agent { get; private set; }

    private float decisionTimer;
    private bool isIncomingPlayerAttack = false;
    private float[] lastState;
    private int lastAction = -1;

    private string ModelFilePath => Path.Combine(Application.persistentDataPath, modelFileName);

    private void Awake()
    {
        // 7 Girdi (State), 24 Gizli Nöron, 7 Çıktı (0-5 Attack, 6 Defence)
        Agent = new DQNAgent(inputSize: 7, hiddenSize: 24, outputSize: 7);

        if (isTrainedMode)
        {
            // 1. Önce oyuncunun oynadıkça güncellediği lokal kayıt var mı bak
            if (Agent.LoadModel(ModelFilePath))
            {
                Debug.Log($"[EnemyController] Güncel eğitilmiş model yüklendi: {ModelFilePath} (Epsilon: {Agent.Epsilon:F3})");
            }
            // 2. Yoksa Assets/Models içinden bağlanan ön eğitimli (pre-trained) modeli yükle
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
            // Eğitilmemiş mod: Sıfır model, tamamen rastgele keşif (Epsilon = 1.0)
            // SaveModelIfAllowed() çağrılsa bile eğitilmiş dosyanın üzerine YAZMAZ.
            Agent.Epsilon = 1.0f;
            Debug.Log("[EnemyController] Eğitilmemiş YZ modu aktif. Eğitilmiş model korunuyor.");
        }
    }

    private void Update()
    {
        // Oyun duraklatıldıysa veya taraflardan biri öldüyse karar alma
        if (GameStateController_sc.getGamePaused()) return;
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

    /// <summary>
    /// Mevcut oyun durumunu 7 elemanlı normalize vektöre çevirir.
    /// </summary>
    public float[] GetCurrentState()
    {
        float maxHp = Mathf.Max(1f, GameStateController_sc.GetMaxHealth());
        float maxPow = Mathf.Max(1f, GameStateController_sc.GetMaxPower());
        GamePhase.gamePhase phase = GameStateController_sc.getGamePhase();

        return new float[]
        {
            GameStateController_sc.getEnemyHealth() / maxHp,                 // [0] Rakip Can (0-1)
            GameStateController_sc.getPlayerHealth() / maxHp,                // [1] Oyuncu Can (0-1)
            GameStateController_sc.getEnemyPower() / maxPow,                 // [2] Rakip Güç (0-1)
            isIncomingPlayerAttack ? 1f : 0f,                                // [3] Gelen Saldırı Var mı?
            phase == GamePhase.gamePhase.playerAttack ? 1f : 0f,             // [4] One-Hot: playerAttack
            phase == GamePhase.gamePhase.inBetween ? 1f : 0f,                // [5] One-Hot: inBetween
            phase == GamePhase.gamePhase.playerDefence ? 1f : 0f             // [6] One-Hot: playerDefence
        };
    }

    /// <summary>
    /// DQN ajanının karar alıp aksiyonu uyguladığı ve anlık ödül/ceza ile öğrendiği ana adım.
    /// </summary>
    public void TakeDecisionStep()
    {
        float[] currentState = GetCurrentState();

        // KURAL TABANLI KARAR YOK: Aksiyon doğrudan DQN sinir ağından seçilir.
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

        // Deneyimi belleğe kaydet ve oyun oynandıkça eğitmeye devam et
        Agent.Remember(currentState, action, reward, nextState, isDone);
        Agent.TrainBatch(batchSize: 32);

        if (isDone)
        {
            SaveModelIfAllowed();
        }
    }

    /// <summary>
    /// Seçilen aksiyonu oyun kurallarına göre uygular ve ödül/ceza puanını hesaplar.
    /// </summary>
    private float ExecuteActionAndEvaluateReward(int action)
    {
        GamePhase.gamePhase currentPhase = GameStateController_sc.getGamePhase();
        bool isDefenceAction = (action == 6);

        // 1. Geçiş fazında (inBetween) hamle yapma cezası
        if (currentPhase == GamePhase.gamePhase.inBetween)
        {
            return -0.5f;
        }

        // 2. Oyuncu saldırı fazındayken (AI'ın savunma yapması gereken faz)
        if (currentPhase == GamePhase.gamePhase.playerAttack)
        {
            if (isDefenceAction)
            {
                OnEnemyDefenceSelected?.Invoke();
                return isIncomingPlayerAttack ? 1.0f : 0.2f;
            }
            else
            {
                // Savunma fazında saldırı seçti -> Ceza
                return -1.0f;
            }
        }

        // 3. Oyuncu savunma fazındayken (AI'ın saldırması gereken faz: playerDefence)
        if (currentPhase == GamePhase.gamePhase.playerDefence)
        {
            if (isDefenceAction)
            {
                // Saldırı sırası kendisindeyken savunma seçti -> Ceza
                return -0.8f;
            }

            AttackInput.attackInput selectedAttack = GameStateController_sc.Attacks[action];

            // Güç harcayan saldırı (attackId 4 veya 5) seçildiyse güç kontrolü
            if (selectedAttack.spendPower)
            {
                float currentPower = GameStateController_sc.getEnemyPower();
                if (currentPower < specialAttackPowerCost)
                {
                    // Yetersiz güç cezası
                    return -0.7f;
                }

                // Güç yeterli: gücü düş ve saldırıyı başlat
                GameStateController_sc.setEnemyPower(currentPower - specialAttackPowerCost);
                OnEnemyAttackSelected?.Invoke(selectedAttack);
                return 1.0f;
            }
            else
            {
                // Normal saldırı: güç kazan ve saldırıyı başlat
                GameStateController_sc.incrementEnemyPower(powerGainPerNormalAttack);
                OnEnemyAttackSelected?.Invoke(selectedAttack);
                return 0.6f;
            }
        }

        return 0f;
    }

    #region Dış Sistemler İçin Geri Bildirim (Işık & Kerem Entegrasyon Metodları)

    /// <summary>
    /// Oyuncu saldırı başlattığında PlayerController_sc tarafından çağrılır.
    /// </summary>
    public void SetIncomingPlayerAttack(bool incoming)
    {
        isIncomingPlayerAttack = incoming;
    }

    /// <summary>
    /// Rakip hasar aldığında veya saldırısı başarılı olduğunda ekstra ödül/ceza verir.
    /// </summary>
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
        // isTrainedMode == false ise DQNAgent.SaveModel dosyanın üzerine YAZMAZ.
        Agent.SaveModel(ModelFilePath, isTrainedMode);
    }

    private void OnApplicationQuit()
    {
        SaveModelIfAllowed();
    }
}