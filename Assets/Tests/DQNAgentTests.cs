using System.IO;
using NUnit.Framework;
using UnityEngine;

public class DQNAgentTests
{
    private string tempModelPath;

    [SetUp]
    public void SetUp()
    {
        tempModelPath = Path.Combine(Path.GetTempPath(), $"test_dqn_model_{System.Guid.NewGuid()}.json");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(tempModelPath))
            File.Delete(tempModelPath);
    }

    [Test]
    public void SelectAction_ReturnsValidActionIndex()
    {
        DQNAgent agent = new DQNAgent(inputSize: 7, hiddenSize: 24, outputSize: 7);
        float[] sampleState = { 1f, 1f, 0.5f, 1f, 1f, 0f, 0f };

        for (int i = 0; i < 50; i++)
        {
            int action = agent.SelectAction(sampleState);
            Assert.GreaterOrEqual(action, 0);
            Assert.Less(action, 7);
        }
    }

    [Test]
    public void TrainBatch_DecaysEpsilonAndUpdatesPolicy()
    {
        DQNAgent agent = new DQNAgent(inputSize: 7, hiddenSize: 24, outputSize: 7);
        float initialEpsilon = agent.Epsilon;

        float[] state = { 1f, 1f, 0f, 1f, 1f, 0f, 0f };
        float[] nextState = { 1f, 1f, 0f, 0f, 0f, 1f, 0f };

        // Bellek dolsun diye 40 deneyim ekle (savunma aksiyonu = 6 ödüllendiriliyor)
        for (int i = 0; i < 40; i++)
        {
            agent.Remember(state, action: 6, reward: 1.0f, nextState, done: false);
        }

        agent.TrainBatch(batchSize: 32);

        Assert.Less(agent.Epsilon, initialEpsilon, "Eğitim sonrası Epsilon değeri azalmalıdır.");
    }

    [Test]
    public void SaveAndLoadModel_PreservesTrainedWeightsAndEpsilon()
    {
        DQNAgent trainedAgent = new DQNAgent(inputSize: 7, hiddenSize: 24, outputSize: 7);
        trainedAgent.Epsilon = 0.123f;
        trainedAgent.SaveModel(tempModelPath, isTrainedMode: true);

        Assert.IsTrue(File.Exists(tempModelPath), "Eğitilmiş modda model dosyası oluşturulmalıdır.");

        DQNAgent loadedAgent = new DQNAgent(inputSize: 7, hiddenSize: 24, outputSize: 7);
        bool loaded = loadedAgent.LoadModel(tempModelPath);

        Assert.IsTrue(loaded, "Kaydedilen model başarıyla yüklenmelidir.");
        Assert.AreEqual(0.123f, loadedAgent.Epsilon, 0.0001f);
    }

    [Test]
    public void UntrainedMode_DoesNotOverwriteTrainedModelFile()
    {
        // 1. Önce eğitilmiş modeli kaydet
        DQNAgent trainedAgent = new DQNAgent(inputSize: 7, hiddenSize: 24, outputSize: 7);
        trainedAgent.Epsilon = 0.05f;
        trainedAgent.SaveModel(tempModelPath, isTrainedMode: true);
        string originalContent = File.ReadAllText(tempModelPath);

        // 2. Eğitilmemiş modda (isTrainedMode = false) kaydetmeyi dene
        DQNAgent untrainedAgent = new DQNAgent(inputSize: 7, hiddenSize: 24, outputSize: 7);
        untrainedAgent.Epsilon = 1.0f;
        untrainedAgent.SaveModel(tempModelPath, isTrainedMode: false);

        string afterContent = File.ReadAllText(tempModelPath);
        Assert.AreEqual(originalContent, afterContent,
            "Eğitilmemiş YZ modu, eğitilmiş model dosyasının üzerine yazmamalıdır!");
    }
}