using System.Collections.Generic;
using UnityEngine;


public class SkillTriger : MonoBehaviour
{
    private Dictionary<(string prev, string curr), double> comboThresholds = new();
}
