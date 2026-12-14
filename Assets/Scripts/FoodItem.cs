using System.Collections.Generic;
using UnityEngine;

public enum FoodType
{
    Meat,
    Fish,
    Fruit,
    Vegetable,
    Insect
}

public class FoodItem : MonoBehaviour
{
    private static readonly List<FoodItem> _allFood = new List<FoodItem>();

    [SerializeField] private FoodType _type;

    public static IReadOnlyList<FoodItem> AllFood
    {
        get { return _allFood; }
    }

    public FoodType Type
    {
        get { return _type; }
    }

    /// <summary>
    /// True once the food has hit something, so animals only go for food that is lying still.
    /// </summary>
    public bool HasLanded { get; private set; }

    private void OnEnable()
    {
        HasLanded = false;
        _allFood.Add(this);
    }

    private void OnDisable()
    {
        _allFood.Remove(this);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HasLanded = true;
    }
}