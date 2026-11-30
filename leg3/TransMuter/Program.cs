// TransMuter — the C# mimic of TheTransMuterAI (Leg 1, C++),
// the AI code optimizer.
//
// Same architecture as the C++: a dummy AI model that only
// checks whether its file exists, a dummy inference engine
// that averages its inputs, and a run function that ties
// them together with a Result that is either a score or an
// error.
//
// Notes on fidelity:
// - The model is a dummy in both languages: it never reads
//   the file, it only asks whether it is there. The file
//   the hub puts in the run folder is empty — zero bytes —
//   and that is enough. A missing file is the only error
//   the program can hit in practice, and it goes to the
//   error stream with exit code 1.
// - The score is the average of ten floats, 0.1 through
//   1.0, added in order in single precision. The sum
//   lands on 5.5 and the average on 0.55, printed with
//   four decimals: 0.5500. The same arithmetic in both
//   languages gives the same float.
// - The model path comes from the first argument when one
//   is given, and from "code_optimizer_model.tflite"
//   otherwise, in both.
// - The inference-failed error exists in the original but
//   main() can never reach it — the features are always
//   ten numbers — and it is ported anyway, proved by the
//   test driver calling predict with nothing in it.

using System;
using System.Globalization;
using System.IO;

namespace TransMuterApp
{
    // Custom error types
    enum AIError
    {
        ModelLoadFailed,
        InferenceFailed,
    }

    // std::expected — a value, or an error.
    class Result<T>
    {
        public bool IsOk { get; }
        public T Value { get; }
        public AIError Error { get; }

        private Result(bool ok, T value, AIError error)
        {
            IsOk = ok;
            Value = value;
            Error = error;
        }

        public static Result<T> Ok(T value) => new Result<T>(true, value, default);
        public static Result<T> Fail(AIError error) => new Result<T>(false, default!, error);
    }

    // Dummy AI Model wrapper
    class DummyAIModel
    {
        public DummyAIModel(string modelPath)
        {
            // Just check if file exists
            IsLoaded = File.Exists(modelPath);
        }

        public bool IsLoaded { get; }
    }

    // Dummy Inference Engine
    class DummyInferenceEngine
    {
        public DummyInferenceEngine(DummyAIModel model) { }

        public Result<float> Predict(ReadOnlySpan<float> inputFeatures)
        {
            if (inputFeatures.IsEmpty)
                return Result<float>.Fail(AIError.InferenceFailed);

            // Simple dummy calculation: average of inputs
            float sum = 0.0f;
            foreach (float v in inputFeatures) sum += v;
            float score = sum / (float)inputFeatures.Length;
            return Result<float>.Ok(score);
        }
    }

    // Run the "AI optimization"
    static class Optimizer
    {
        public static Result<float> RunCodeOptimization(string modelPath)
        {
            var model = new DummyAIModel(modelPath);
            if (!model.IsLoaded)
                return Result<float>.Fail(AIError.ModelLoadFailed);

            var engine = new DummyInferenceEngine(model);
            float[] features = { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1.0f };
            return engine.Predict(features);
        }
    }

    // Entry point
    class Program
    {
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--test")
            {
                TestDriver.Run();
                return 0;
            }

            // C++ argc counts the program name, so its argv[1]
            // is our args[0]: args.Length > 0 here is argc > 1
            // there.
            string modelPath = args.Length > 0
                ? args[0]
                : "code_optimizer_model.tflite";

            Result<float> result = Optimizer.RunCodeOptimization(modelPath);

            if (result.IsOk)
            {
                Console.Write("✅ AI Optimization Score: "
                    + result.Value.ToString("F4", CultureInfo.InvariantCulture) + "\n");
                return 0;
            }
            else
            {
                string errorMsg = result.Error switch
                {
                    AIError.ModelLoadFailed => "Model file not found",
                    AIError.InferenceFailed => "AI inference failed",
                    _ => "Unknown error",
                };
                Console.Error.Write("❌ Error: " + errorMsg + "\n");
                return 1;
            }
        }
    }

    // ===============================
    // Test driver — the paths main() never takes: an empty
    // prediction, a missing model, and the score arithmetic
    // on other inputs.
    // ===============================
    static class TestDriver
    {
        public static void Run()
        {
            var model = new DummyAIModel("definitely-not-there.tflite");
            Console.Write("model(missing).is_loaded=" + model.IsLoaded + "\n");

            string tmp = Path.GetTempFileName();
            var model2 = new DummyAIModel(tmp);
            Console.Write("model(temp file).is_loaded=" + model2.IsLoaded + "\n");

            var engine = new DummyInferenceEngine(model2);

            Result<float> empty = engine.Predict(Array.Empty<float>());
            Console.Write("predict(empty).ok=" + empty.IsOk + " error=" + empty.Error + "\n");

            Result<float> one = engine.Predict(new float[] { 0.5f });
            Console.Write("predict([0.5]).ok=" + one.IsOk + " value="
                + one.Value.ToString("F4", CultureInfo.InvariantCulture) + "\n");

            Result<float> three = engine.Predict(new float[] { 1.0f, 2.0f, 3.0f });
            Console.Write("predict([1,2,3]).ok=" + three.IsOk + " value="
                + three.Value.ToString("F4", CultureInfo.InvariantCulture) + "\n");

            Result<float> missing = Optimizer.RunCodeOptimization("definitely-not-there.tflite");
            Console.Write("run(missing).ok=" + missing.IsOk + " error=" + missing.Error + "\n");

            Result<float> withTmp = Optimizer.RunCodeOptimization(tmp);
            Console.Write("run(temp file).ok=" + withTmp.IsOk + " value="
                + withTmp.Value.ToString("F4", CultureInfo.InvariantCulture) + "\n");

            File.Delete(tmp);

            // The raw float sum, before the division.
            float sum = 0.0f;
            foreach (float v in new float[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1.0f })
                sum += v;
            Console.Write("sum(0.1..1.0)=" + sum.ToString("G9", CultureInfo.InvariantCulture)
                + " score=" + (sum / 10.0f).ToString("F4", CultureInfo.InvariantCulture) + "\n");
        }
    }
}
