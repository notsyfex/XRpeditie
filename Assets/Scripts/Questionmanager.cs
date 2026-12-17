using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using TMPro;

public class QuestionManager : MonoBehaviour
{
    [Serializable]
    public class Interaction
    {
        public string interactionName;

        public InputActionReference button;

        [Header("Text Under Button")]
        public string buttonText;

        public TMP_Text buttonTextUI;

        [Header("Text On Interaction UI")]
        [TextArea(2, 5)]
        public string interactionText;

        [Header("What Happens")]
        public UnityEvent onInteract;
    }

    [Serializable]
    public class Answer
    {
        public InputActionReference button;

        [Header("Answer Text")]
        public string answerText;

        public TMP_Text answerTextUI;

        [Header("Is This The Right Answer?")]
        public bool isCorrect;

        [Header("What Happens")]
        public UnityEvent onAnswer;
    }

    [Serializable]
    public class Question
    {
        [Header("Question Settings")]
        [TextArea(2, 5)]
        public string questionText;

        [Tooltip("Parent of everything that belongs to this question")]
        public GameObject questionParent;

        public GameObject questionCanvas;

        [Header("Question UI")]
        public TMP_Text questionTextUI;

        [Header("Button To Answer UI")]
        public InputActionReference openAnswerButton;

        public string openAnswerText = "Answer";

        public TMP_Text openAnswerTextUI;

        [Header("Interactions")]
        public List<Interaction> interactions =
            new List<Interaction>();

        [Header("Answer UI")]
        public GameObject answerUI;

        public TMP_Text answerQuestionTextUI;

        public TMP_Text answerResultTextUI;

        [Header("Answers")]
        public List<Answer> answers =
            new List<Answer>();
    }

    [Header("Interaction UI")]
    public TMP_Text interactionTextUI;

    [Header("Result Settings")]
    public string correctText = "Correct!";

    public string wrongText = "Wrong, try again.";

    public float nextQuestionDelay = 2f;

    public float wrongAnswerDelay = 2f;

    [Header("Question List")]
    public List<Question> questions =
        new List<Question>();

    [Header("When The Last Question Is Correct")]
    public UnityEvent onAllCorrect;

    private int currentQuestion = 0;

    private bool onAnswerScreen = false;

    // While true, no input is read
    private bool isLocked = false;

    private void Start()
    {
        EnableAllActions();
        ShowQuestion(0);
    }

    // Check the buttons of the current screen
    private void Update()
    {
        if (isLocked || currentQuestion >= questions.Count)
            return;

        Question question = questions[currentQuestion];

        if (onAnswerScreen)
            CheckAnswerScreen(question);
        else
            CheckQuestionScreen(question);
    }

    private void CheckQuestionScreen(Question question)
    {
        if (WasPressed(question.openAnswerButton))
        {
            ShowAnswerUI();
            return;
        }

        foreach (Interaction interaction
                 in question.interactions)
        {
            if (WasPressed(interaction.button))
            {
                Interact(interaction);
                return;
            }
        }
    }

    private void CheckAnswerScreen(Question question)
    {
        foreach (Answer answer in question.answers)
        {
            if (WasPressed(answer.button))
            {
                GiveAnswer(question, answer);
                return;
            }
        }
    }

    // Check the answer and only continue when it is correct
    private void GiveAnswer(Question question, Answer answer)
    {
        SetText(
            question.answerResultTextUI,
            answer.isCorrect ? correctText : wrongText
        );

        answer.onAnswer.Invoke();

        if (answer.isCorrect)
            StartCoroutine(GoToNextQuestion());
        else
            StartCoroutine(WaitAfterWrongAnswer(question));
    }

    // Block all input for a moment, then allow a new guess
    private IEnumerator WaitAfterWrongAnswer(Question question)
    {
        isLocked = true;

        yield return new WaitForSeconds(wrongAnswerDelay);

        SetText(question.answerResultTextUI, "");
        isLocked = false;
    }

    // Wait a moment so the player can read the result
    private IEnumerator GoToNextQuestion()
    {
        isLocked = true;

        yield return new WaitForSeconds(nextQuestionDelay);

        if (currentQuestion < questions.Count - 1)
        {
            isLocked = false;
            ShowQuestion(currentQuestion + 1);
        }
        else
        {
            onAllCorrect.Invoke();
        }
    }

    // Show the text and run the event
    private void Interact(Interaction interaction)
    {
        SetText(interactionTextUI, interaction.interactionText);

        interaction.onInteract.Invoke();
    }

    // Turn on every action that is used
    private void EnableAllActions()
    {
        foreach (Question question in questions)
        {
            EnableAction(question.openAnswerButton);

            foreach (Interaction interaction
                     in question.interactions)
            {
                EnableAction(interaction.button);
            }

            foreach (Answer answer in question.answers)
            {
                EnableAction(answer.button);
            }
        }
    }

    private void EnableAction(InputActionReference reference)
    {
        if (reference != null)
            reference.action.Enable();
    }

    private bool WasPressed(InputActionReference reference)
    {
        return reference != null &&
               reference.action.WasPerformedThisFrame();
    }

    // Show the question UI
    public void ShowQuestion(int index)
    {
        if (index < 0 || index >= questions.Count)
            return;

        currentQuestion = index;
        onAnswerScreen = false;

        HideAllCanvases();

        Question question = questions[index];

        SetActive(question.questionParent, true);
        SetActive(question.questionCanvas, true);
        SetVisible(question.questionTextUI, true);

        // Empty the interaction text
        SetText(interactionTextUI, "");

        UpdateTexts(question);
    }

    // Show the answer UI of the current question
    public void ShowAnswerUI()
    {
        onAnswerScreen = true;

        HideAllCanvases();

        Question question = questions[currentQuestion];

        // Hide the question text, so it is not on screen twice
        if (question.questionTextUI != question.answerQuestionTextUI)
            SetVisible(question.questionTextUI, false);

        SetActive(question.questionParent, true);
        SetActive(question.answerUI, true);

        SetText(interactionTextUI, "");
        SetText(question.answerResultTextUI, "");

        UpdateTexts(question);
    }

    // Put all texts of this question on screen
    private void UpdateTexts(Question question)
    {
        SetText(question.questionTextUI, question.questionText);
        SetText(question.answerQuestionTextUI, question.questionText);
        SetText(question.openAnswerTextUI, question.openAnswerText);

        foreach (Interaction interaction
                 in question.interactions)
        {
            SetText(
                interaction.buttonTextUI,
                interaction.buttonText
            );
        }

        foreach (Answer answer in question.answers)
        {
            SetText(answer.answerTextUI, answer.answerText);
        }
    }

    private void SetText(TMP_Text textUI, string text)
    {
        if (textUI != null)
            textUI.text = text;
    }

    private void SetVisible(TMP_Text textUI, bool visible)
    {
        if (textUI != null)
            textUI.gameObject.SetActive(visible);
    }

    private void SetActive(GameObject target, bool active)
    {
        if (target != null)
            target.SetActive(active);
    }

    // Turn off everything of every question
    private void HideAllCanvases()
    {
        foreach (Question question in questions)
        {
            SetActive(question.questionCanvas, false);
            SetActive(question.answerUI, false);
            SetActive(question.questionParent, false);
        }
    }
}