using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;

public class BackendLauncher : MonoBehaviour
{
    [Header("Path")]
    public string pythonFolder = "Directory with main.py";
    public string pythonExe = "python";
    public string arguments = "main.py --checkpoint ./checkpoint/checkpoint_blender_pvsnet_lite_256x256.pth --detector yolo";

    public float timeoutSeconds = 90f;

    public bool IsReady { get; private set; }

    private Process python;
    private volatile bool readyFlag;

    IEnumerator Start()
    {

        StartBackend();
        if (python == null) yield break;

        float t0 = Time.time;
        yield return new WaitUntil(() =>
            readyFlag || python.HasExited || Time.time - t0 > timeoutSeconds);

        if (readyFlag)
        {
            IsReady = true;
            UnityEngine.Debug.Log("Python READY " + (Time.time - t0).ToString("F1") + " s");
        }
        else if (python.HasExited)
            UnityEngine.Debug.LogError("Python crashed");
        else
            UnityEngine.Debug.LogError("Python Timeout " + timeoutSeconds + " s");
    }

    void StartBackend()
    {
        string root = Application.isEditor
            ? Directory.GetParent(Application.dataPath).FullName
            : Directory.GetParent(Application.dataPath).FullName;

        string workDir = Path.GetFullPath(Path.Combine(root, pythonFolder));
        string exe = Path.IsPathRooted(pythonExe)
            ? pythonExe
            : (pythonExe == "python" ? "python" : Path.GetFullPath(Path.Combine(root, pythonExe)));

        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = arguments,
            WorkingDirectory = workDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        python = new Process { StartInfo = psi, EnableRaisingEvents = true };
        python.OutputDataReceived += (s, e) => { if (e.Data != null) UnityEngine.Debug.Log("[PY] " + e.Data); };
        python.ErrorDataReceived += (s, e) => { if (e.Data != null) UnityEngine.Debug.LogError("[PY] " + e.Data); };

        try
        {
            python.Start();
            python.BeginOutputReadLine();
            python.BeginErrorReadLine();
            UnityEngine.Debug.Log("python started " + python.Id);
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError("pytohn start fail: " + ex.Message);
        }
    }

    void OnApplicationQuit() => StopBackend();
    void OnDestroy() => StopBackend();

    void StopBackend()
    {
        try
        {
            if (python != null && !python.HasExited)
                python.Kill();
        }
        catch { }
    }
}