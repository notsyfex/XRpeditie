using Unity.VisualScripting;
using UnityEngine;

public class ButtonUI : MonoBehaviour
{
     public enum UiState
    {
        StartMenu,
        Default,
        RedMenu,
        QuestionMenu,
    }

    public enum QuestionPhase
    {
        questionOne,
        questionTwo,
        questionThree,
        answerPhase,
    }

    private UiState _currentState = UiState.StartMenu;
    private QuestionPhase _currentQuestionState = QuestionPhase.questionOne;
    public UiState CurrentState => _currentState;
    public QuestionPhase QuestionState => _currentQuestionState;
    public AnimationManager StartAnimation;

    private ButtonInputManager _buttonInputManager;
    private float InteractionDelay = 10f;

    private void Start()
    {
        _buttonInputManager = GetComponent<ButtonInputManager>();
    }

    public void RedButton()
    {
        // activates start animation if pressed
        if (_currentState == UiState.StartMenu)
        {
            _currentState = UiState.Default;
            StartAnimation.IsStartActivated = true;
        }
        //redmenu toggle
        if (_currentState == UiState.Default)
        {
            _currentState = UiState.RedMenu;
        }
        else if (_currentState == UiState.RedMenu)
        {
            _currentState = UiState.QuestionMenu;
        }
        else if (_currentState == UiState.QuestionMenu)
        {
            _currentState = UiState.RedMenu;
        }
        Debug.Log(_currentState);
    }
    public void BlueButton()
    {
        // activates start animation if pressed
        if (_currentState == UiState.StartMenu)
        {
            _currentState = UiState.Default;
            StartAnimation.IsStartActivated = true;
        }
        // interactions//////////////////////////////////////
        if (_currentQuestionState == QuestionPhase.questionOne && _currentState == UiState.RedMenu)
        {
            //insert interactions 1
            Debug.Log("inter1");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        if (_currentQuestionState == QuestionPhase.questionTwo && _currentState == UiState.RedMenu)
        {
            //insert interactions 2
            Debug.Log("inter2");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        if (_currentQuestionState == QuestionPhase.questionThree && _currentState == UiState.RedMenu)
        {
            //insert interactions 3
            Debug.Log("inter3");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        //questions//////////////////////////////////////////
        if (_currentQuestionState == QuestionPhase.questionOne && _currentState == UiState.QuestionMenu)
        {
            //insert interactions question1
            Debug.Log("question 1");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
            _currentQuestionState = QuestionPhase.questionTwo;
        }
        else if (_currentQuestionState == QuestionPhase.questionTwo && _currentState == UiState.QuestionMenu)
        {
            //insert interactions question2
            Debug.Log("question 2");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
            _currentQuestionState = QuestionPhase.questionThree;
        }
        else if (_currentQuestionState == QuestionPhase.questionThree && _currentState == UiState.QuestionMenu)
        {
            //insert interactions question3
            Debug.Log("question 3");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
            _currentQuestionState = QuestionPhase.answerPhase;
        }
        //answerphase////////////////////////////////////////
        else if (_currentQuestionState == QuestionPhase.answerPhase && _currentState == UiState.QuestionMenu)
        {
            //insert interactions answerphase
            Debug.Log("answer!");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        Debug.Log(_currentState);
    }
    public void YellowButton()
    {
        // activates start animation if pressed
        if (_currentState == UiState.StartMenu)
        {
            _currentState = UiState.Default;
            StartAnimation.IsStartActivated = true;
        }
        // interactions//////////////////////////////////////
        if (_currentQuestionState == QuestionPhase.questionOne && _currentState == UiState.RedMenu)
        {
            //insert interactions 1
            Debug.Log("inter1");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        if (_currentQuestionState == QuestionPhase.questionTwo && _currentState == UiState.RedMenu)
        {
            //insert interactions 2
            Debug.Log("inter2");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        if (_currentQuestionState == QuestionPhase.questionThree && _currentState == UiState.RedMenu)
        {
            //insert interactions 3
            Debug.Log("inter3");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        //questions//////////////////////////////////////////
        if (_currentQuestionState == QuestionPhase.questionOne && _currentState == UiState.QuestionMenu)
        {
            //insert interactions question1
            Debug.Log("question 1");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
            _currentQuestionState = QuestionPhase.questionTwo;
        }
        else if (_currentQuestionState == QuestionPhase.questionTwo && _currentState == UiState.QuestionMenu)
        {
            //insert interactions question2
            Debug.Log("question 2");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
            _currentQuestionState = QuestionPhase.questionThree;
        }
        else if (_currentQuestionState == QuestionPhase.questionThree && _currentState == UiState.QuestionMenu)
        {
            //insert interactions question3
            Debug.Log("question 3");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
            _currentQuestionState = QuestionPhase.answerPhase;
        }
        //answerphase////////////////////////////////////////
        else if (_currentQuestionState == QuestionPhase.answerPhase && _currentState == UiState.QuestionMenu)
        {
            //insert interactions answerphase
            Debug.Log("answer!");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        Debug.Log(_currentState);
    }
    public void GreenButton()
    {
        // activates start animation if pressed
        if (_currentState == UiState.StartMenu)
        {
            _currentState = UiState.Default;
            StartAnimation.IsStartActivated = true;
        }
        // interactions//////////////////////////////////////
        if (_currentQuestionState == QuestionPhase.questionOne && _currentState == UiState.RedMenu)
        {
            //insert interactions 1
            Debug.Log("inter1");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        if (_currentQuestionState == QuestionPhase.questionTwo && _currentState == UiState.RedMenu)
        {
            //insert interactions 2
            Debug.Log("inter2");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        if (_currentQuestionState == QuestionPhase.questionThree && _currentState == UiState.RedMenu)
        {
            //insert interactions 3
            Debug.Log("inter3");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        //questions//////////////////////////////////////////
        if ( _currentQuestionState == QuestionPhase.questionOne && _currentState == UiState.QuestionMenu)
        {
            //insert interactions question1
            Debug.Log("question 1");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
            _currentQuestionState = QuestionPhase.questionTwo;
        }
        else if (_currentQuestionState == QuestionPhase.questionTwo && _currentState == UiState.QuestionMenu)
        {
            //insert interactions question2
            Debug.Log("question 2");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
            _currentQuestionState = QuestionPhase.questionThree;
        }
        else if (_currentQuestionState == QuestionPhase.questionThree && _currentState == UiState.QuestionMenu)
        {
            //insert interactions question3
            Debug.Log("question 3");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
            _currentQuestionState = QuestionPhase.answerPhase;
        }
        //answerphase////////////////////////////////////////
        else if (_currentQuestionState == QuestionPhase.answerPhase && _currentState == UiState.QuestionMenu)
        {
            //insert interactions answerphase
            Debug.Log("answer!");
            _buttonInputManager.CurrentButtonDelay = InteractionDelay;
        }
        Debug.Log(_currentState);
    }
}
