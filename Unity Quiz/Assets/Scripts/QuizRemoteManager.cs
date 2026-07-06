using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class QuizRemoteManager : MonoBehaviour
{
    [Header("Remote manifest & cache")]
    [Tooltip("URL to a JSON manifest describing available quiz versions")]
    public string manifestUrl; // e.g. https://example.com/quizzes/manifest.json

    [Tooltip("Passphrase used to decrypt AES-encrypted quizzes (leave empty if not used)")]
    public string encryptionPassphrase;

    [Tooltip("UI Dropdown used to select quiz version")]
    public Dropdown versionDropdown;

    [Tooltip("If true, will auto-load the first manifest entry on start")]
    public bool autoLoadFirst = true;

    [Tooltip("Name used to form local cache file names (will append _version.json)")]
    public string quizId = "Quiz_Default";

    // Internal
    private List<ManifestEntry> manifestEntries = new List<ManifestEntry>();
    private string cacheFolder;

    void Awake()
    {
        cacheFolder = Path.Combine(Application.persistentDataPath, "quizzes");
        if (!Directory.Exists(cacheFolder)) Directory.CreateDirectory(cacheFolder);
    }

    IEnumerator Start()
    {
        if (string.IsNullOrEmpty(manifestUrl))
        {
            Debug.LogError("manifestUrl not set on QuizRemoteManager.");
            yield break;
        }

        yield return StartCoroutine(DownloadManifest(manifestUrl));

        PopulateDropdown();

        if (autoLoadFirst && manifestEntries.Count > 0)
        {
            versionDropdown.value = 0;
            OnVersionSelected(0);
        }

        // Hook dropdown callback
        versionDropdown.onValueChanged.AddListener(OnVersionSelected);
    }

    #region Manifest
    // Manifest JSON structure:
    // { "entries": [ { "version":"1.0", "url":"https://.../quiz_v1.enc.json", "encrypted": true }, ... ] }
    [Serializable]
    private class Manifest
    {
        public ManifestEntry[] entries;
    }

    [Serializable]
    private class ManifestEntry
    {
        public string version;
        public string url;
        public bool encrypted = false;
        public string notes; // optional
    }

    private IEnumerator DownloadManifest(string url)
    {
        using (UnityWebRequest www = UnityWebRequest.Get(url))
        {
            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"Failed to download manifest: {www.error}. Trying local cache fallback.");
                yield break;
            }

            try
            {
                Manifest m = JsonUtility.FromJson<Manifest>(www.downloadHandler.text);
                manifestEntries = new List<ManifestEntry>(m.entries ?? new ManifestEntry[0]);
                Debug.Log($"Loaded manifest with {manifestEntries.Count} entries.");
            }
            catch (Exception e)
            {
                Debug.LogError("Failed to parse manifest JSON: " + e);
            }
        }
    }
    #endregion

    #region UI Dropdown
    private void PopulateDropdown()
    {
        versionDropdown.ClearOptions();
        List<string> options = new List<string>();

        for (int i = 0; i < manifestEntries.Count; i++)
        {
            var e = manifestEntries[i];
            string label = $"{e.version}" + (e.encrypted ? " (enc)" : "");
            if (!string.IsNullOrEmpty(e.notes)) label += $" - {e.notes}";
            options.Add(label);
        }

        if (options.Count == 0)
        {
            options.Add("No remote quizzes found");
        }

        versionDropdown.AddOptions(options);
    }

    public void OnVersionSelected(int index)
    {
        if (index < 0 || index >= manifestEntries.Count)
        {
            Debug.LogWarning("Invalid dropdown index selected.");
            return;
        }

        StartCoroutine(LoadQuizVersion(manifestEntries[index]));
    }
    #endregion

    #region Load / Cache
    private IEnumerator LoadQuizVersion(ManifestEntry entry)
    {
        string cachePath = GetCachePathForVersion(entry.version);

        // Try remote download first
        bool downloaded = false;
        string payload = null;

        using (UnityWebRequest www = UnityWebRequest.Get(entry.url))
        {
            yield return www.SendWebRequest();
            if (www.result == UnityWebRequest.Result.Success)
            {
                payload = www.downloadHandler.text;
                downloaded = true;
                Debug.Log($"Downloaded quiz version {entry.version} from remote.");
            }
            else
            {
                Debug.LogWarning($"Failed to download quiz version {entry.version}: {www.error}");
            }
        }

        // If remote failed, try to load from cache
        if (!downloaded)
        {
            if (File.Exists(cachePath))
            {
                payload = File.ReadAllText(cachePath);
                Debug.Log($"Loaded quiz version {entry.version} from local cache.");
            }
            else
            {
                Debug.LogError($"No remote copy and no local cache for version {entry.version}.");
                yield break;
            }
        }
        else
        {
            // Save remote payload to cache (raw; if encrypted, store encrypted text)
            try
            {
                File.WriteAllText(cachePath, payload);
                Debug.Log($"Cached quiz version {entry.version} to {cachePath}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Failed to cache quiz: {e}");
            }
        }

        // Decrypt if necessary
        string json = payload;
        if (entry.encrypted)
        {
            if (string.IsNullOrEmpty(encryptionPassphrase))
            {
                Debug.LogError("Quiz is encrypted but encryptionPassphrase is empty.");
                yield break;
            }
            try
            {
                json = AESUtil.DecryptStringFromBase64(json, encryptionPassphrase);
            }
            catch (Exception e)
            {
                Debug.LogError("Failed to decrypt quiz JSON: " + e);
                yield break;
            }
        }

        // Parse quiz JSON
        QuizData quiz = null;
        try
        {
            quiz = JsonUtility.FromJson<QuizData>(json);
            if (quiz == null || quiz.questions == null || quiz.questions.Length == 0)
            {
                Debug.LogError("Parsed quiz JSON is empty or invalid.");
                yield break;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to parse quiz JSON: " + e);
            yield break;
        }

        // Randomize questions
        List<Question> qlist = new List<Question>(quiz.questions);
        FisherYatesShuffle(qlist);

        // Put randomized questions back into quiz object
        quiz.questions = qlist.ToArray();

        // Hand off loaded quiz to quiz manager (you will implement this)
        OnQuizLoaded(quiz);
    }

    private string GetCachePathForVersion(string version)
    {
        string safeName = $"{SanitizeFileName(quizId)}_{SanitizeFileName(version)}.json";
        return Path.Combine(cacheFolder, safeName);
    }

    private string SanitizeFileName(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            s = s.Replace(c, '_');
        return s;
    }
    #endregion

    #region Utilities
    private void FisherYatesShuffle<T>(List<T> list)
    {
        System.Random rnd = new System.Random();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rnd.Next(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }
    #endregion

    #region Hook for consuming code
    // Replace or subscribe to this to integrate into your existing quiz display flow.
    // Example: assign a delegate, or find QuizManager and call a method on it.
    protected virtual void OnQuizLoaded(QuizData quiz)
    {
        Debug.Log($"Quiz loaded: {quiz.quizName} v{quiz.version} ({quiz.questions.Length} questions).");
        // Example:
        // var qm = FindObjectOfType<YourQuizManagerScript>();
        // if (qm != null) qm.InitializeWithQuiz(quiz);
    }
    #endregion
}

