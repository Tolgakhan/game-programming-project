using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class DQNAgent
{
    public int InputSize { get; }
    public int HiddenSize { get; }
    public int OutputSize { get; }

    public float Epsilon = 1.0f;
    public float MinEpsilon = 0.05f;
    public float EpsilonDecay = 0.995f;
    public float Gamma = 0.95f;
    public float LearningRate = 0.005f;

    // Target Network (Hedef Ağ) güncelleme sıklığı
    public int TargetUpdateFrequency = 50;
    private int trainStepCounter = 0;

    // Ana Ağ (Online Network) ağırlıkları
    private float[] w1; // InputSize * HiddenSize
    private float[] b1; // HiddenSize
    private float[] w2; // HiddenSize * OutputSize
    private float[] b2; // OutputSize

    // Hedef Ağ (Target Network) ağırlıkları
    private float[] targetW1;
    private float[] targetB1;
    private float[] targetW2;
    private float[] targetB2;

    private readonly List<Experience> memory = new List<Experience>();
    private readonly int maxMemorySize = 5000;
    private readonly System.Random rng = new System.Random();

    private struct Experience
    {
        public float[] State;
        public int Action;
        public float Reward;
        public float[] NextState;
        public bool Done;
    }

    [Serializable] // Bu sınıf, model ağırlıklarını JSON formatında kaydetmek ve yüklemek için kullanılır.
    private class ModelWeights
    {
        public float[] w1;
        public float[] b1;
        public float[] w2;
        public float[] b2;
        public float epsilon;
    }

    public DQNAgent(int inputSize = 7, int hiddenSize = 24, int outputSize = 7)
    {
        InputSize = inputSize;
        HiddenSize = hiddenSize;
        OutputSize = outputSize;
        InitializeWeights();
    }

    private void InitializeWeights()
    {
        w1 = new float[InputSize * HiddenSize];
        b1 = new float[HiddenSize];
        w2 = new float[HiddenSize * OutputSize];
        b2 = new float[OutputSize];

        targetW1 = new float[InputSize * HiddenSize];
        targetB1 = new float[HiddenSize];
        targetW2 = new float[HiddenSize * OutputSize];
        targetB2 = new float[OutputSize];

        float scale1 = Mathf.Sqrt(2f / InputSize);
        for (int i = 0; i < w1.Length; i++)
            w1[i] = ((float)rng.NextDouble() * 2f - 1f) * scale1;

        float scale2 = Mathf.Sqrt(2f / HiddenSize);
        for (int i = 0; i < w2.Length; i++)
            w2[i] = ((float)rng.NextDouble() * 2f - 1f) * scale2;

        UpdateTargetNetwork();
    }

    /// <summary>
    /// Ana ağın (Online Network) güncel ağırlıklarını Hedef Ağa (Target Network) kopyalar.
    /// </summary>
    public void UpdateTargetNetwork()
    {
        Array.Copy(w1, targetW1, w1.Length);
        Array.Copy(b1, targetB1, b1.Length);
        Array.Copy(w2, targetW2, w2.Length);
        Array.Copy(b2, targetB2, b2.Length);
    }

    public float[] Forward(float[] state, out float[] hidden)
    {
        return ForwardInternal(state, w1, b1, w2, b2, out hidden);
    }

    private float[] ForwardTarget(float[] state)
    {
        return ForwardInternal(state, targetW1, targetB1, targetW2, targetB2, out _);
    }

    private float[] ForwardInternal(float[] state, float[] weights1, float[] bias1, float[] weights2, float[] bias2, out float[] hidden)
    {
        hidden = new float[HiddenSize];
        for (int j = 0; j < HiddenSize; j++)
        {
            float sum = bias1[j];
            for (int i = 0; i < InputSize; i++)
                sum += state[i] * weights1[i * HiddenSize + j];
            hidden[j] = sum > 0f ? sum : 0f; // ReLU
        }

        float[] qValues = new float[OutputSize];
        for (int k = 0; k < OutputSize; k++)
        {
            float sum = bias2[k];
            for (int j = 0; j < HiddenSize; j++)
                sum += hidden[j] * weights2[j * OutputSize + k];
            qValues[k] = sum; // Linear Q-değeri
        }

        return qValues; 
    }

    public int SelectAction(float[] state)
    {
        // Epsilon-Greedy: Başlangıçta rastgele, zamanla öğrenilmiş en iyi aksiyon
        // Epsilon değeri, eğitim ilerledikçe azalır ve ajan daha fazla öğrenir.
        if (rng.NextDouble() < Epsilon)
            return rng.Next(OutputSize);

        float[] qValues = Forward(state, out _);
        int bestAction = 0;
        float maxQ = qValues[0];

        for (int i = 1; i < OutputSize; i++)
        {
            if (qValues[i] > maxQ)
            {
                maxQ = qValues[i];
                bestAction = i;
            }
        }

        return bestAction;
    }

    public void Remember(float[] state, int action, float reward, float[] nextState, bool done)
    {
        if (memory.Count >= maxMemorySize)
            memory.RemoveAt(0);

        memory.Add(new Experience
        {
            State = (float[])state.Clone(),
            Action = action,
            Reward = reward,
            NextState = (float[])nextState.Clone(),
            Done = done
        });
    }

    public void TrainBatch(int batchSize = 32)
    {
        if (memory.Count < batchSize) return;

        for (int b = 0; b < batchSize; b++)
        {
            Experience exp = memory[rng.Next(memory.Count)];

            float[] qValues = Forward(exp.State, out float[] hidden);
            float target = exp.Reward;

            if (!exp.Done)
            {
                // Hedef Q-değeri kararlılık için Target Network üzerinden hesaplanır
                float[] nextQ = ForwardTarget(exp.NextState);
                float maxNextQ = nextQ[0];
                for (int i = 1; i < OutputSize; i++)
                    if (nextQ[i] > maxNextQ) maxNextQ = nextQ[i];

                target += Gamma * maxNextQ;
            }

            // Gradient clipping ile stabil güncelleme (yalnızca ana ağ güncellenir)
            float dOut = Mathf.Clamp(qValues[exp.Action] - target, -1f, 1f);
            float[] dHidden = new float[HiddenSize];

            for (int j = 0; j < HiddenSize; j++)
            {
                int w2Idx = j * OutputSize + exp.Action;
                dHidden[j] = hidden[j] > 0f ? dOut * w2[w2Idx] : 0f;
                w2[w2Idx] -= LearningRate * dOut * hidden[j];
            }
            b2[exp.Action] -= LearningRate * dOut;

            for (int j = 0; j < HiddenSize; j++)
            {
                if (dHidden[j] == 0f) continue;

                for (int i = 0; i < InputSize; i++)
                    w1[i * HiddenSize + j] -= LearningRate * dHidden[j] * exp.State[i];

                b1[j] -= LearningRate * dHidden[j];
            }
        }

        trainStepCounter++;
        if (trainStepCounter % TargetUpdateFrequency == 0)
        {
            UpdateTargetNetwork();
        }

        if (Epsilon > MinEpsilon)
            Epsilon = Mathf.Max(MinEpsilon, Epsilon * EpsilonDecay);
    }

    /// <summary>
    /// Eğitilmemiş modda (isTrainedMode = false) eğitilmiş modelin üzerine YAZMAZ.
    /// </summary>
    public void SaveModel(string filePath, bool isTrainedMode)
    {
        if (!isTrainedMode)
        {
            Debug.Log("[DQNAgent] Eğitilmemiş mod aktif: Eğitilmiş model dosyası korundu.");
            return;
        }

        string dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        ModelWeights data = new ModelWeights
        {
            w1 = w1,
            b1 = b1,
            w2 = w2,
            b2 = b2,
            epsilon = Epsilon
        };

        File.WriteAllText(filePath, JsonUtility.ToJson(data));
    }

    public bool LoadModel(string filePath)
    {
        if (!File.Exists(filePath)) return false;

        string json = File.ReadAllText(filePath);
        return LoadModelFromJson(json);
    }

    public bool LoadModelFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return false;

        ModelWeights data = JsonUtility.FromJson<ModelWeights>(json);
        if (data == null || data.w1 == null || data.w1.Length != w1.Length)
            return false;

        w1 = data.w1;
        b1 = data.b1;
        w2 = data.w2;
        b2 = data.b2;
        Epsilon = data.epsilon;

        // Model yüklendiğinde Target Network de senkronize edilir
        UpdateTargetNetwork();
        return true;
    }
}