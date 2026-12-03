using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class uiManager : MonoBehaviour
{
    public ButtonUI buttonUI;
    public GameObject RedMenu;
    public GameObject BlueSubMenu;
    public GameObject YellowSubMenu;
    public GameObject GreenSubMenu;
    public GameObject QuestionMenu;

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

        if (buttonUI.CurrentState == ButtonUI.UiState.BlueSubMenu)
        {
            BlueSubMenu.SetActive(true);
        }
        else
        {
            BlueSubMenu.SetActive(false);
        }

        if (buttonUI.CurrentState == ButtonUI.UiState.YellowSubMenu)
        {
            YellowSubMenu.SetActive(true);
        }
        else
        {
            YellowSubMenu.SetActive(false);
        }

        if (buttonUI.CurrentState == ButtonUI.UiState.GreenSubMenu)
        {
            GreenSubMenu.SetActive(true);
        }
        else
        {
            GreenSubMenu.SetActive(false);
        }
        //question menu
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
    }
}
