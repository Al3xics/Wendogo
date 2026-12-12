using UnityEditor.Recorder;
var rc = System.AppDomain.CurrentDomain.GetData("wendigoRec") as RecorderController;
if (rc == null) return "no recorder";
var was = rc.IsRecording();
rc.StopRecording();
return "stopped (was recording " + was + ", started " + System.AppDomain.CurrentDomain.GetData("wendigoRecStart") + ")";
