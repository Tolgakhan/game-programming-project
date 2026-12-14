using System.IO;
using NUnit.Framework;
using UnityEngine;

public class EnemyControllerTests
{
    private GameObject enemyObj;
    private EnemyController_sc enemyController;
    private string tempModelFileName;
    private string fullTempModelPath;

    [SetUp]
    public void SetUp()
    {
        // Her test öncesi merkezi oyun durumunu sıfırla
        GameStateController_sc.setGamePaused(true);
        GameStateController_sc.setPlayerHealth(GameStateController_sc.GetMaxHealth());
        GameStateController_sc.setEnemyHealth(GameStateController_sc.GetMaxHealth());
        GameStateController_sc.setPlayerPower(0f);
        GameStateController_sc.setEnemyPower(0f);
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);

        tempModelFileName = $"test_enemy_ctrl_{System.Guid.NewGuid()}.json";
        fullTempModelPath = Path.Combine(Application.persistentDataPath, tempModelFileName);

        enemyObj = new GameObject("TestEnemyAI");
        enemyController = enemyObj.AddComponent<EnemyController_sc>();
        enemyController.isTrainedMode = false;
        enemyController.modelFileName = tempModelFileName;
        enemyController.specialAttackPowerCost = 50f;
        enemyController.powerGainPerNormalAttack = 20f;

        // EditMode testlerinde Unity Awake()'i otomatik çağırmadığı için manuel tetikliyoruz
        var awakeMethod = typeof(EnemyController_sc).GetMethod(
            "Awake",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
        );
        awakeMethod?.Invoke(enemyController, null);
    }

    [TearDown]
    public void TearDown()
    {
        if (enemyObj != null)
            Object.DestroyImmediate(enemyObj);

        if (File.Exists(fullTempModelPath))
            File.Delete(fullTempModelPath);
    }

    [Test]
    public void GetCurrentState_ReturnsNormalized7ElementVectorWithCorrectOneHotPhase()
    {
        GameStateController_sc.setEnemyHealth(50f);   // 0.5
        GameStateController_sc.setPlayerHealth(80f);  // 0.8
        GameStateController_sc.setEnemyPower(25f);    // 0.25
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerDefence);
        enemyController.SetIncomingPlayerAttack(true);

        float[] state = enemyController.GetCurrentState();

        Assert.AreEqual(7, state.Length, "State vektörü 7 elemanlı olmalıdır.");
        Assert.AreEqual(0.5f, state[0], 0.001f);
        Assert.AreEqual(0.8f, state[1], 0.001f);
        Assert.AreEqual(0.25f, state[2], 0.001f);
        Assert.AreEqual(1.0f, state[3], 0.001f);
        Assert.AreEqual(0.0f, state[4], 0.001f); // playerAttack
        Assert.AreEqual(0.0f, state[5], 0.001f); // inBetween
        Assert.AreEqual(1.0f, state[6], 0.001f); // playerDefence

        for (int i = 0; i < state.Length; i++)
        {
            Assert.GreaterOrEqual(state[i], 0f);
            Assert.LessOrEqual(state[i], 1f);
        }
    }

    [Test]
    public void TakeDecisionStep_InPlayerAttackPhase_NeverTriggersEnemyAttack()
    {
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerAttack);
        GameStateController_sc.setEnemyPower(100f);

        bool attackTriggered = false;
        enemyController.OnEnemyAttackSelected += _ => attackTriggered = true;

        // Epsilon = 1.0 ile rastgele tüm aksiyonları denerken playerAttack fazında saldırı event'i hiç tetiklenmemeli
        for (int i = 0; i < 30; i++)
        {
            enemyController.TakeDecisionStep();
        }

        Assert.IsFalse(attackTriggered, "playerAttack fazında düşman saldırısı tetiklenmemelidir.");
        Assert.AreEqual(100f, GameStateController_sc.getEnemyPower(), 0.001f, "Yanlış fazda güç harcanmamalıdır.");
    }

    [Test]
    public void TakeDecisionStep_WithZeroPower_NeverTriggersSpecialAttackOrNegativePower()
    {
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerDefence);
        GameStateController_sc.setEnemyPower(0f);

        bool specialAttackTriggered = false;
        enemyController.OnEnemyAttackSelected += atk =>
        {
            if (atk.spendPower) specialAttackTriggered = true;
        };

        // Güç yetersizken özel saldırı seçilse bile engellenmeli; normal saldırı seçilirse güç yalnızca artabilir
        for (int i = 0; i < 15; i++)
        {
            GameStateController_sc.setEnemyPower(0f);
            enemyController.TakeDecisionStep();
            Assert.GreaterOrEqual(GameStateController_sc.getEnemyPower(), 0f, "Rakip gücü sıfırın altına düşmemelidir.");
        }

        Assert.IsFalse(specialAttackTriggered, "Yetersiz güçte özel saldırı (spendPower=true) tetiklenmemelidir.");
    }

    [Test]
    public void TakeDecisionStep_InPlayerDefencePhase_UpdatesPowerCorrectlyOnValidAttacks()
    {
        GameStateController_sc.setGamePhase(GamePhase.gamePhase.playerDefence);
        GameStateController_sc.setEnemyPower(50f);

        int normalAttackCount = 0;
        int specialAttackCount = 0;

        enemyController.OnEnemyAttackSelected += atk =>
        {
            if (atk.spendPower) specialAttackCount++;
            else normalAttackCount++;
        };

        for (int i = 0; i < 40; i++)
        {
            GameStateController_sc.setEnemyPower(50f);
            enemyController.TakeDecisionStep();

            float powerAfter = GameStateController_sc.getEnemyPower();
            // Ya normal saldırı yapıp +20 kazandı (70), ya özel saldırı yapıp -50 harcadı (0), ya da savunma seçip ceza yedi (50)
            bool isValidPowerState = Mathf.Approximately(powerAfter, 70f) ||
                                     Mathf.Approximately(powerAfter, 0f) ||
                                     Mathf.Approximately(powerAfter, 50f);

            Assert.IsTrue(isValidPowerState, $"Beklenmeyen güç değeri oluştu: {powerAfter}");
        }

        Assert.Greater(normalAttackCount + specialAttackCount, 0, "En az bir geçerli saldırı gerçekleşmelidir.");
    }

    [Test]
    public void SaveModelIfAllowed_WhenUntrainedMode_DoesNotOverwriteExistingFile()
    {
        // Önce mevcut bir ön eğitimli model dosyası oluştur
        DQNAgent dummyTrained = new DQNAgent(7, 24, 7);
        dummyTrained.Epsilon = 0.05f;
        dummyTrained.SaveModel(fullTempModelPath, isTrainedMode: true);
        string originalJson = File.ReadAllText(fullTempModelPath);

        // Eğitilmemiş modda kaydetmeyi tetikle
        enemyController.isTrainedMode = false;
        enemyController.SaveModelIfAllowed();

        string currentJson = File.ReadAllText(fullTempModelPath);
        Assert.AreEqual(originalJson, currentJson, "Eğitilmemiş modda kayıtlı model dosyası korunmalıdır.");
    }
}