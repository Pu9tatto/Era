using System;
using UnityEngine;

public enum DiceType
{
    Farmer,
    Warrior, 
    Cleric, 
    Townsman 
}

[Serializable]
public class DiceTypeConfig
{
    public DiceType type;
    public DicePrefab prefab;
    public string displayName;
    public Color color;
}