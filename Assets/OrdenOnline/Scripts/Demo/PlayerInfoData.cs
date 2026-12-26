using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerInfoData : MonoBehaviour
{
    [SerializeField, InspectorName("Check")]
    private Transform check_;
    [SerializeField, InspectorName("Name")]
    private TMP_Text name_;
    [SerializeField, InspectorName("Color")]
    private Image color_;

    public Transform GetCheck()
    {
        return check_;
    }

    public TMP_Text GetName()
    {
        return name_;
    }

    public Image GetColor()
    {
        return color_;
    }
}