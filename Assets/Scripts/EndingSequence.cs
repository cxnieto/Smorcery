using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class EndingSequence : MonoBehaviour
{
    public static bool trueEnding;

    public Text title;
    public Text message;
    public GameObject ohNo;
    public GameObject trueBattleButton;
    public float revealDelay = 2.5f;
    public float buttonDelay = 0.8f;
    [TextArea] public string trueTitle = "Fin verdadero";
    [TextArea] public string trueMessage = "Graham venció a su sombra quemada. La magia de Merlín por fin está a salvo.";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        trueEnding = false;
    }

    void Start()
    {
        ohNo.SetActive(false);
        trueBattleButton.SetActive(false);

        if (trueEnding)
        {
            trueEnding = false;
            title.text = trueTitle;
            message.text = trueMessage;
            return;
        }

        StartCoroutine(Reveal());
    }

    IEnumerator Reveal()
    {
        yield return new WaitForSeconds(revealDelay);
        ohNo.SetActive(true);
        yield return new WaitForSeconds(buttonDelay);
        trueBattleButton.SetActive(true);
    }
}
