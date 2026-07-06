using System;
[Serializable]
public class Question
{
    public string questionText;
    public string[] options;
    public int correctAnswerIndex;
}

[Serializable]
public class QuizData
{
    public string quizId;
    public string quizName;
    public string version;
    public Question[] questions;
}
