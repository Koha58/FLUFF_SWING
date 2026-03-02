using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using ExcelDataReader;

/// <summary>
/// Excelファイルからスポーンデータを読み込み、UnityのScriptableObjectとして生成する
/// エディタ拡張ウィンドウ。
/// 
/// <para>
/// 主な機能:
/// 1. 指定されたExcelファイルの全シートを順番に読み込み。
/// 2. 各シートのデータをSpawnDataEntryとして解析。
/// 3. シートごとにSpawnDataSOを生成して指定フォルダに保存。
/// 4. アセットの保存・更新を自動で行う。
/// </para>
///
/// <para>
/// 使用例:
/// Tools → SpawnData Excel Importer からウィンドウを開き、
/// Excelファイルパスと保存先を指定して「Import All Sheets」を押すと
/// ScriptableObjectが自動生成される。
/// </para>
///
/// <para>
/// 注意点:
/// - Excelの1行目はヘッダーとしてスキップされる。
/// - 必須列は6列(id, type, prefabName, x, y, z)。
/// - 保存先フォルダはResources配下を推奨。
/// </para>
/// </summary>
public class SpawnDataExcelImporter : EditorWindow
{
    // Excelファイルのパス（デフォルト）
    string excelPath = "Assets/Data/SpawnData.xlsx";
    // ScriptableObjectを保存するフォルダ（Resources内推奨）
    string saveFolder = "Assets/Resources/SpawnData/";

    // メニューからエディタウィンドウを開くためのメソッド
    [MenuItem("Tools/SpawnData Excel Importer")]
    public static void ShowWindow()
    {
        // ウィンドウを表示
        GetWindow<SpawnDataExcelImporter>("SpawnData Excel Importer");
    }

    // エディタウィンドウのGUI描画
    void OnGUI()
    {
        GUILayout.Label("Excel File Path (.xlsx)");
        excelPath = EditorGUILayout.TextField(excelPath); // Excelファイルパス入力欄

        GUILayout.Label("Save Folder (inside Resources)");
        saveFolder = EditorGUILayout.TextField(saveFolder); // 保存先フォルダ入力欄

        // ボタンを押したらExcelをインポート
        if (GUILayout.Button("Import All Sheets"))
        {
            ImportExcel();
        }
    }

    // Excelファイルを読み込み、各シートをScriptableObjectとして生成
    void ImportExcel()
    {
        // Excelファイル存在確認
        if (!File.Exists(excelPath))
        {
            Debug.LogError($"Excelファイルが見つかりません: {excelPath}");
            return;
        }

        // ファイルを開く
        using var stream = File.Open(excelPath, FileMode.Open, FileAccess.Read);
        using var reader = ExcelReaderFactory.CreateReader(stream);

        // 全シートを処理
        do
        {
            string sheetName = reader.Name.Trim(); // シート名取得
            List<SpawnDataEntry> entries = new List<SpawnDataEntry>();

            bool isHeader = true; // 1行目はヘッダーなのでスキップ

            while (reader.Read())
            {
                if (isHeader) { isHeader = false; continue; } // ヘッダー行をスキップ

                if (reader.FieldCount < 6) continue; // 必要列が不足していたらスキップ

                try
                {
                    SpawnDataEntry entry = new SpawnDataEntry();

                    entry.id = reader.GetInt32(0);
                    entry.type = reader.GetString(1).Trim();
                    entry.prefabName = reader.GetString(2).Trim();

                    float x = float.Parse(reader.GetValue(3).ToString());
                    float y = float.Parse(reader.GetValue(4).ToString());
                    float z = float.Parse(reader.GetValue(5).ToString());
                    entry.position = new Vector3(x, y, z);

                    // Dir（任意列）: 空欄なら None
                    entry.dir = SpawnDir.None;

                    if (reader.FieldCount >= 7) // Dir列が存在するときだけ読む
                    {
                        var cell = reader.GetValue(6);
                        string s = cell?.ToString().Trim().ToUpperInvariant();

                        // 空欄なら None のまま
                        if (!string.IsNullOrEmpty(s))
                            entry.dir = ParseDir(s); // "U/D/L/R" or "UP/DOWN/LEFT/RIGHT"
                    }

                    entries.Add(entry);
                }
                catch
                {
                    Debug.LogWarning($"[{sheetName}] 行 {reader.Depth + 1} でデータ解析に失敗しました");
                }
            }

            // エントリが無ければ次のシートへ
            if (entries.Count == 0) continue;

            string path = Path.Combine(saveFolder, $"{sheetName}.asset");
            string dirPath = Path.GetDirectoryName(path);
            if (!Directory.Exists(dirPath))
                Directory.CreateDirectory(dirPath);

            // 既存SOを読み込む
            var dataSO = AssetDatabase.LoadAssetAtPath<SpawnDataSO>(path);

            if (dataSO == null)
            {
                // 新規作成
                dataSO = ScriptableObject.CreateInstance<SpawnDataSO>();
                dataSO.entries = entries.ToArray();
                AssetDatabase.CreateAsset(dataSO, path);

                Debug.Log($"🆕 新規作成: {sheetName} → {path} ({entries.Count}件)");
            }
            else
            {
                // ★既存を更新
                dataSO.entries = entries.ToArray();
                EditorUtility.SetDirty(dataSO);

                Debug.Log($"🔄 更新: {sheetName} → {path} ({entries.Count}件)");
            }

        } while (reader.NextResult()); // 次のシートへ

        // アセットを保存・リフレッシュ
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("✅ Excelの全シートをSpawnDataSOとして生成完了！");
    }

    private static SpawnDir ParseDir(string s)
    {
        switch (s)
        {
            case "U":
            case "UP":
                return SpawnDir.Up;

            case "D":
            case "DOWN":
                return SpawnDir.Down;

            case "L":
            case "LEFT":
                return SpawnDir.Left;

            case "R":
            case "RIGHT":
                return SpawnDir.Right;

            default:
                Debug.LogWarning($"Invalid Dir value: '{s}' (use U/D/L/R). Using None.");
                return SpawnDir.None;
        }
    }
}

