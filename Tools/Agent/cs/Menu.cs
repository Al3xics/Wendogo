using System.Linq;
using UnityEngine;
using UnityEngine.UI;
// Drives the lobby like a player: Menu.cs with CMD replaced by "host Name Session" | "join Name CODE" | "ready" | "start" | "state"
var args = "CMD".Split(' ');
Button Btn(string name) => Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.name == name && b.interactable);
void Type(TMPro.TMP_InputField f, string v) { f.text = v; f.onEndEdit.Invoke(v); }
var sm = Wendogo.SessionManager.Instance;
switch (args[0])
{
    case "host":
    {
        Btn("Host B")?.onClick.Invoke();
        var c = Object.FindObjectsByType<Wendogo.CreateSession>(FindObjectsInactive.Include).First();
        Type(c.playerNameInputField, args[1]);
        Type(c.sessionNameInputField, args[2]);
        c.createSessionButton.onClick.Invoke();
        return "creating as " + args[1];
    }
    case "join":
    {
        Btn("Join B")?.onClick.Invoke();
        var j = Object.FindObjectsByType<Wendogo.JoinSessionByCode>(FindObjectsInactive.Include).First();
        Type(j.playerNameInputField, args[1]);
        j.enterCodeInputField.text = args[2];
        j.joinButton.onClick.Invoke();
        return "joining " + args[2] + " as " + args[1];
    }
    case "ready": { var b = Btn("Is Ready B"); b?.onClick.Invoke(); return b ? "ready pressed" : "no ready button"; }
    case "start": { var b = Btn("Start Game B"); b?.onClick.Invoke(); return b ? "start pressed" : "no start button"; }
    default:
    {
        var s = sm != null ? sm.ActiveSession : null;
        return $"scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} | session {(s == null ? "none" : s.Name + " code " + s.Code + " players " + s.PlayerCount + " host " + s.IsHost)} | lang {Wendogo.Loc.Language}";
    }
}
