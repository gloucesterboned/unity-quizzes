using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.Networking;
using TMPro;
using System;

public class UnityBasicsQuiz : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        public string questionText;
        public string[] options;
        public int correctAnswerIndex;
    }

    public TMP_Text questionText;
    public TMP_Text[] optionTexts;
    public Button[] optionButtons;
    public TMP_Text resultText;

    private string playerName = "unknown";
    private string googleScriptURL = "https://script.google.com/macros/s/AKfycbx4hIzRwXaNvUfTGxAOsL9KpJitZgRBO4eWUduRl7sO7xy-q1eNivbYCRfgD3N-BpoP/exec";

    private List<Question> questions;
    private int currentQuestionIndex = 0;
    private int score = 0;

    void Start()
    {
        // Get username from Windows (i.e. should be their student ID)
        playerName = Environment.UserName;
        playerName = System.Text.RegularExpressions.Regex.Replace(playerName, @"[^a-zA-Z0-9_\-\.]", "_");


        // Initialize all questions
        questions = new List<Question>
        {
            new Question { questionText = "What is the purpose of Start()?", options = new string[] {"Runs every frame", "Runs once when enabled", "Stops the game", "Draws objects"}, correctAnswerIndex = 1 },
            new Question { questionText = "What does Update() do?", options = new string[] {"Runs once per frame", "Loads a scene", "Draws UI", "Runs once at start"}, correctAnswerIndex = 0 },
            new Question { questionText = "What is a MonoBehaviour?", options = new string[] {"3D model", "Base class for scripts", "Sound effect", "Texture"}, correctAnswerIndex = 1 },
            new Question { questionText = "Which type stores whole numbers?", options = new string[] {"int", "float", "string", "bool"}, correctAnswerIndex = 0 },
            new Question { questionText = "Which type stores decimal numbers?", options = new string[] {"int", "float", "string", "bool"}, correctAnswerIndex = 1 },
            new Question { questionText = "Which type stores text?", options = new string[] {"int", "float", "string", "bool"}, correctAnswerIndex = 2 },
            new Question { questionText = "Which type stores true/false?", options = new string[] {"int", "float", "string", "bool"}, correctAnswerIndex = 3 },
            new Question { questionText = "What does Transform represent?", options = new string[] {"Position/rotation/scale", "Texture", "Audio", "Code"}, correctAnswerIndex = 0 },
            new Question { questionText = "What is a GameObject?", options = new string[] {"Script", "Scene object", "Sound", "Texture"}, correctAnswerIndex = 1 },
            new Question { questionText = "What does a Rigidbody do?", options = new string[] {"Adds physics behavior", "Adds sound", "Adds color", "Adds rotation"}, correctAnswerIndex = 0 },
            new Question { questionText = "What does the Vector3.zero property represent?", options = new string[] { "A vector pointing upward (0, 1, 0)", "A vector with all components set to zero (0, 0, 0)", "A vector of undefined magnitude", "The world origin position in 2D space" }, correctAnswerIndex = 1 },
            new Question { questionText = "Which input method detects if a key is held down every frame?", options = new string[] { "Input.GetKeyDown()", "Input.GetKeyUp()", "Input.GetKey()", "Input.GetButtonUp()" }, correctAnswerIndex = 2 },
            new Question { questionText = "How can you move a CharacterController component in Unity?", options = new string[] { "By directly modifying its Transform position", "By using controller.Move() with a movement vector", "By adding a Rigidbody and using AddForce()", "By enabling gravity in the Inspector" }, correctAnswerIndex = 1 },
            new Question { questionText = "What happens if you modify a UI element’s RectTransform in the Scene view?", options = new string[] { "It changes only the visual appearance but not the layout", "It adjusts the position, rotation, or size of the UI element within its Canvas", "It changes the GameObject’s scale permanently in world space", "It resets all anchors and pivot points to defaults" }, correctAnswerIndex = 1 },
            new Question { questionText = "Which coordinate system does the RectTransform component primarily use?", options = new string[] { "World space", "Screen space or canvas space", "Local space only", "Physics space" }, correctAnswerIndex = 1 },
            new Question { questionText = "If you want a UI button to trigger a method in your script, what must you do?", options = new string[] { "Attach an EventTrigger component and add a collider", "Write an Update() function checking Input.GetMouseButtonDown()", "Add an OnClick() event in the Button component and assign your function", "Add the script as a Canvas Renderer" }, correctAnswerIndex = 2 },
            new Question { questionText = "Which method is best for smooth movement based on player input and frame rate?", options = new string[] { "Multiplying by Time.deltaTime", "Using fixed values each frame", "Calling WaitForSeconds() inside Update()", "Setting Time.timeScale to 1" }, correctAnswerIndex = 0 },
            new Question { questionText = "When using CharacterController.Move(), what must you manually handle for realistic movement?", options = new string[] { "Lighting updates", "Collision detection", "Gravity and jumping", "Transform parenting" }, correctAnswerIndex = 2 },
            new Question { questionText = "What does Vector3.Distance(a, b) return?", options = new string[] { "The midpoint between a and b", "The direction from a to b", "The straight-line distance between the two points", "A normalized vector from a to b" }, correctAnswerIndex = 2 },
            new Question { questionText = "What do the anchor points in a UI element’s RectTransform control?", options = new string[] { "The pivot rotation of the camera", "How the element’s position and size adapt to its parent’s size", "The sorting order of UI layers", "The font alignment within a Text component" }, correctAnswerIndex = 1 }
        };

        DisplayQuestion();
    }

    void DisplayQuestion()
    {
        foreach (Button b in optionButtons) 
        {
            b.interactable = true;
        }
        if (currentQuestionIndex >= questions.Count)
        {
            EndQuiz();
            return;
        }

        Question q = questions[currentQuestionIndex];
        questionText.text = $"Q{currentQuestionIndex + 1}. {q.questionText}";

        for (int i = 0; i < optionTexts.Length; i++)
        {
            optionTexts[i].text = q.options[i];
            int index = i;
            optionButtons[i].onClick.RemoveAllListeners();
            optionButtons[i].onClick.AddListener(() => OnAnswerSelected(index));
        }
        resultText.text = "";
    }

    void OnAnswerSelected(int chosenIndex)
    {
        foreach (Button b in optionButtons) 
        {
            b.interactable = false;
        }
        Question q = questions[currentQuestionIndex];
        bool isCorrect = chosenIndex == q.correctAnswerIndex;
        if (isCorrect)
        {
            score++;
            resultText.text = "Correct!";
        }
        else
        {
            resultText.text = $"Incorrect! Correct: {q.options[q.correctAnswerIndex]}";
        }

        // Upload answer to Google Sheets
        StartCoroutine(SendToGoogleSheets(q.questionText, q.options[chosenIndex], isCorrect));

        currentQuestionIndex++;
        Invoke(nameof(DisplayQuestion), 1.5f);
    }

    void EndQuiz()
    {
        questionText.text = "Quiz Complete!";
        resultText.text = $"Final Score: {score}/{questions.Count}";
        foreach (Button b in optionButtons) b.gameObject.SetActive(false);
        foreach (TMP_Text t in optionTexts) t.gameObject.SetActive(false);

        // Upload final score
        StartCoroutine(SendToGoogleSheets("Final Score", $"{score}/{questions.Count}", true));
    }

    IEnumerator SendToGoogleSheets(string question, string answer, bool correct)
    {
        if (string.IsNullOrEmpty(googleScriptURL))
        {
            Debug.LogWarning("Google Script URL not set!");
            yield break;
        }

        Dictionary<string, object> data = new Dictionary<string, object>
        {
            { "playerName", playerName },
            { "score", $"{score}/{questions.Count}" },
            { "question", question },
            { "answer", answer },
            { "correct", correct.ToString() }
        };

        string json = JsonUtility.ToJson(new SerializableDict(data));
        using (UnityWebRequest www = UnityWebRequest.PostWwwForm(googleScriptURL, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
                Debug.LogError("Upload failed: " + www.error);
            else
                Debug.Log("Uploaded to Google Sheets: " + www.downloadHandler.text);
        }
    }

    [System.Serializable]
    private class SerializableDict
    {
        public string playerName;
        public string score;
        public string question;
        public string answer;
        public string correct;

        public SerializableDict(Dictionary<string, object> dict)
        {
            playerName = dict["playerName"].ToString();
            score = dict["score"].ToString();
            question = dict["question"].ToString();
            answer = dict["answer"].ToString();
            correct = dict["correct"].ToString();
        }
    }
}

