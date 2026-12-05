using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;

namespace ReportEngine.Designer.Wpf;

/// <summary>
/// 批量预览/导出（mail-merge）数据加载：顶层数组 JSON → 每份一个数据源字典。
/// 契约与 web 端 batchData 一致：[ {数据源名:[{列:值},...]}, ... ]，一个元素 = 一个独立文档。
/// </summary>
internal static class BatchDataLoader
{
    public static List<Dictionary<string, List<Dictionary<string, object>>>> LoadFile(string path)
    {
        return Parse(File.ReadAllText(path));
    }

    public static List<Dictionary<string, List<Dictionary<string, object>>>> Parse(string json)
    {
        var root = JToken.Parse(json);
        if (root is not JArray arr)
            throw new InvalidDataException("批量数据 JSON 必须是顶层数组：[ {数据源:[行,...]}, ... ]");

        var payloads = new List<Dictionary<string, List<Dictionary<string, object>>>>();
        foreach (var item in arr)
        {
            if (item is not JObject payload)
                throw new InvalidDataException("顶层数组的每个元素必须是数据源对象");

            var ds = new Dictionary<string, List<Dictionary<string, object>>>();
            foreach (var source in payload.Properties())
            {
                if (source.Value is not JArray rows)
                    throw new InvalidDataException($"数据源 \"{source.Name}\" 必须是行数组");

                var list = new List<Dictionary<string, object>>();
                foreach (var row in rows)
                {
                    if (row is not JObject r)
                        throw new InvalidDataException($"数据源 \"{source.Name}\" 的行必须是对象");

                    var d = new Dictionary<string, object>();
                    foreach (var kv in r.Properties())
                        d[kv.Name] = ToClrValue(kv.Value);
                    list.Add(d);
                }
                ds[source.Name] = list;
            }
            payloads.Add(ds);
        }
        return payloads;
    }

    private static object ToClrValue(JToken token)
    {
        switch (token.Type)
        {
            case JTokenType.Integer:
            case JTokenType.Float:
                return token.ToObject<double>();
            case JTokenType.Boolean:
                return token.ToObject<bool>();
            case JTokenType.Null:
            case JTokenType.Undefined:
                return "";
            default:
                return token.ToString();
        }
    }
}
