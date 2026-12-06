using System.Linq;
using TurnBattle;
using UnityEditor;
using UnityEngine;

public sealed class PartyDebugWindow : EditorWindow
{
    int selectedLeader, selectedMember;
    string message;

    [MenuItem("Turn Battle/리더 설정")]
    static void OpenLeader() { Open(); }
    [MenuItem("Turn Battle/파티원 추가")]
    static void OpenMember() { Open(); }
    static void Open() { GetWindow<PartyDebugWindow>("파티 설정").Show(); }

    void OnGUI()
    {
        EditorGUILayout.LabelField("플레이 테스트 파티", EditorStyles.boldLabel);
        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Play 모드에서 게임을 시작한 뒤 맵 화면에서 사용할 수 있습니다.", MessageType.Info);
            return;
        }
        var view = Object.FindFirstObjectByType<BattleView>();
        var run = view != null ? view.EditorRun : null;
        if (run == null) { EditorGUILayout.HelpBox("진행 중인 게임을 찾을 수 없습니다.", MessageType.Info); return; }
        if (run.Stage != RunStage.Map)
        {
            EditorGUILayout.HelpBox("전투나 이벤트가 끝난 뒤 맵 화면에서 설정할 수 있습니다.", MessageType.Info);
            return;
        }
        var party = run.Party.ToArray();
        EditorGUILayout.LabelField("현재 파티", string.Join(", ", party.Select(p => p.definition.name)));
        selectedLeader = Mathf.Clamp(selectedLeader, 0, party.Length - 1);
        selectedLeader = EditorGUILayout.Popup("리더", selectedLeader, party.Select(p => p.definition.name).ToArray());
        if (GUILayout.Button("리더 설정")) { run.EditorSetCaptain(party[selectedLeader]); selectedLeader = 0; message = "리더를 변경했습니다."; }
        EditorGUILayout.Space();
        var available = run.EditorAvailableAllies.Where(a => a != null && !party.Any(p => p.definition == a)).ToArray();
        if (available.Length == 0) EditorGUILayout.HelpBox("추가할 수 있는 동료가 없습니다.", MessageType.Info);
        else
        {
            selectedMember = Mathf.Clamp(selectedMember, 0, available.Length - 1);
            selectedMember = EditorGUILayout.Popup("동료", selectedMember, available.Select(a => a.name).ToArray());
            using (new EditorGUI.DisabledScope(party.Length >= RunState.MaxPartySize))
                if (GUILayout.Button("파티원 추가")) { run.EditorAddPartyMember(available[selectedMember]); selectedMember = 0; message = "파티원을 추가했습니다."; }
            if (party.Length >= RunState.MaxPartySize) EditorGUILayout.HelpBox("파티는 최대 3명입니다.", MessageType.Info);
        }
        if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.None);
    }
    void OnInspectorUpdate() { Repaint(); }
}
