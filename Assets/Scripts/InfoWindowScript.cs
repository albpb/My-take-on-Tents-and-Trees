using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InfoWindowScript : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI text;

    // por defecto, diremos que el texto de la seed es el primero.
    [SerializeField]
    private List<string> texts;

    [SerializeField]
    private float _timeInterval = 1f;
    private int _maxLines = 16;

    private float timer = 0f;


    void Start()
    {

        text.text = "";

        for (int i = 0; i < _maxLines; i++)
        {
            addNewLine();
        }
        timer = 0f;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= _timeInterval)
        {
            int i = text.text.IndexOf('\n');    

            text.text = text.text.Substring(i + 1);
            addNewLine();
            timer = 0;

            
        }
    }

    private void addNewLine()
    {
        int rnd = Random.Range(0, texts.Count);

        string actualStr = "";
        bool notWrite = false;
        for (int i = 0; i < texts[rnd].Length; i++)
        {
            char c = texts[rnd][i];
            if (c == '{')
            {
                actualStr += GameScript.Instance.getSeed();
                notWrite = true;
            }
            else if (c == '}' || c == ']')
            {
                notWrite = false;
                continue; // oopsie ugly code my bad
            }
            else if (c == '[')
            {
                actualStr += "[" + Random.Range(64, 4092) + "MB ]";
                notWrite = true;
            }

            if (!notWrite)
            {
                actualStr += texts[rnd][i];
            }
        }

        if (text.text == "")
        {
            text.text += actualStr;
        }
        else text.text += '\n' + actualStr;

    }
}
