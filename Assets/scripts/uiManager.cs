using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class uiManager : MonoBehaviour
{
    public ButtonUI buttonUI;
    public GameObject RedMenu;
    public GameObject QuestionButton;
    public GameObject BlueSubMenu;
    public GameObject YellowSubMenu;
    public GameObject GreenSubMenu;
    public GameObject QuestionMenu;
    public GameObject QuestionOneText;
    public GameObject QuestionTwoText;
    public GameObject QuestionThreeText;

    private Image[] QuestionMenuChildren;
   
    private void Start()
    {
        QuestionMenuChildren = GetComponentsInChildren<Image>();
    }
    void Update()
    {
        if (buttonUI.CurrentState == ButtonUI.UiState.RedMenu)
        {
            RedMenu.SetActive(true);
        }
        else
        {
            RedMenu.SetActive(false);
        }
        if (buttonUI.CurrentState == ButtonUI.UiState.RedMenu)
        {
            QuestionButton.SetActive(false);
        }
        else
        {
            QuestionButton.SetActive(true);
        }

        if (buttonUI.CurrentState == ButtonUI.UiState.RedMenu|| buttonUI.CurrentState == ButtonUI.UiState.QuestionMenu)
        {
            BlueSubMenu.SetActive(true);
        }
        else
        {
            BlueSubMenu.SetActive(false);
        }

        if (buttonUI.CurrentState == ButtonUI.UiState.RedMenu || buttonUI.CurrentState == ButtonUI.UiState.QuestionMenu)
        {
            YellowSubMenu.SetActive(true);
        }
        else
        {
            YellowSubMenu.SetActive(false);
        }

        if (buttonUI.CurrentState == ButtonUI.UiState.RedMenu || buttonUI.CurrentState == ButtonUI.UiState.QuestionMenu)
        {
            GreenSubMenu.SetActive(true);
        }
        else
        {
            GreenSubMenu.SetActive(false);
        }

        //question UI////
        if (buttonUI.QuestionState == ButtonUI.QuestionPhase.questionOne)
        {
            QuestionOneText.SetActive(true);
        }
        else
        {
            QuestionOneText.SetActive(false);
        }
        if (buttonUI.QuestionState == ButtonUI.QuestionPhase.questionTwo)
        {
            QuestionTwoText.SetActive(true);
        }
        else
        {
            QuestionTwoText.SetActive(false);
        }
        if (buttonUI.QuestionState == ButtonUI.QuestionPhase.questionThree)
        {
            QuestionThreeText.SetActive(true);
        }
        else
        {
            QuestionThreeText.SetActive(false);
        }
        //question menu
        /*
        if (buttonUI.CurrentState == ButtonUI.UiState.QuestionMenu)
        {
            for (int i = 0; i < QuestionMenuChildren.Length; i++)
            {
                QuestionMenuChildren[i].color = new Color(1, 1, 1, 1);
            }
            
        }
        else
        {
            for (int i = 0; i < QuestionMenuChildren.Length; i++)
            {
                QuestionMenuChildren[i].color = new Color(1, 1, 1, 0.5f);
            }
        }
    */
        }
}
