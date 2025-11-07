using System;
using System.IO;
using System.Text;
using ESRI.ArcGIS.Geoprocessor;
using ESRI.ArcGIS.Geoprocessing;
using ESRI.ArcGIS.esriSystem;
using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.DataSourcesGDB;

namespace ArcEngineGPTools
{
    /// <summary>
    /// 正确使用Geoprocessor和IGeoProcessor2的示例
    /// 根据ArcObjects .NET文档规范实现
    /// </summary>
    public class GeoprocessorCorrectUsage
    {
        /// <summary>
        /// 方法1：使用托管的Geoprocessor类（推荐用于简单场景）
        /// 这是ESRI.ArcGIS.Geoprocessor命名空间下的托管类
        /// </summary>
        public static bool ExecuteWithManagedGP(string inputFeatureClass, string whereClause, string pythonScriptPath)
        {
            // 使用托管的Geoprocessor类
            Geoprocessor gp = null;
            
            try
            {
                Console.WriteLine("=== 使用托管Geoprocessor类执行Python脚本 ===");
                
                // 验证脚本文件
                if (!File.Exists(pythonScriptPath))
                {
                    Console.WriteLine("错误：Python脚本不存在 - " + pythonScriptPath);
                    return false;
                }
                
                // 初始化托管的Geoprocessor
                gp = new Geoprocessor();
                gp.OverwriteOutput = true;
                gp.AddOutputsToMap = false;
                
                // 处理输入要素类路径
                string processedPath = ProcessFeatureClassPath(inputFeatureClass);
                Console.WriteLine("处理后的要素类路径: " + processedPath);
                
                // 设置环境变量
                if (processedPath.Contains(".sde") || processedPath.Contains(".gdb"))
                {
                    string workspace = ExtractWorkspace(processedPath);
                    if (!string.IsNullOrEmpty(workspace))
                    {
                        gp.SetEnvironmentValue("workspace", workspace);
                        Console.WriteLine("设置工作空间: " + workspace);
                    }
                }
                
                // 设置临时工作空间
                string tempFolder = Path.GetTempPath();
                gp.SetEnvironmentValue("scratchWorkspace", tempFolder);
                
                // 创建参数数组
                IVariantArray parameters = new VarArrayClass();
                parameters.Add(processedPath);
                parameters.Add(whereClause);
                
                Console.WriteLine("执行Python脚本: " + pythonScriptPath);
                Console.WriteLine("参数1 (要素类): " + processedPath);
                Console.WriteLine("参数2 (WHERE条件): " + whereClause);
                
                // 执行Python脚本
                IGeoProcessorResult result = gp.Execute(pythonScriptPath, parameters, null);
                
                // 检查执行结果
                if (result.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("=== 执行成功 ===");
                    
                    // 显示所有消息
                    for (int i = 0; i < result.MessageCount; i++)
                    {
                        Console.WriteLine(result.GetMessage(i));
                    }
                    
                    // 尝试获取返回值
                    if (result.OutputCount > 0)
                    {
                        object output = result.GetOutput(0);
                        if (output != null)
                        {
                            Console.WriteLine("输出结果: " + output.ToString());
                        }
                    }
                    
                    return true;
                }
                else
                {
                    Console.WriteLine("=== 执行失败 ===");
                    Console.WriteLine("状态: " + result.Status.ToString());
                    
                    // 显示错误消息
                    for (int i = 0; i < result.MessageCount; i++)
                    {
                        Console.WriteLine(result.GetMessage(i));
                    }
                    
                    // 显示GP消息
                    PrintManagedGPMessages(gp);
                    
                    return false;
                }
            }
            catch (System.Runtime.InteropServices.COMException comEx)
            {
                Console.WriteLine("COM异常: " + comEx.Message);
                Console.WriteLine("错误代码: 0x" + comEx.ErrorCode.ToString("X"));
                
                if (gp != null)
                {
                    PrintManagedGPMessages(gp);
                }
                
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine("异常: " + ex.Message);
                Console.WriteLine("堆栈跟踪: " + ex.StackTrace);
                
                if (gp != null)
                {
                    PrintManagedGPMessages(gp);
                }
                
                return false;
            }
        }
        
        /// <summary>
        /// 方法2：使用COM的IGeoProcessor2接口（用于复杂场景或兼容性需求）
        /// 这是ESRI.ArcGIS.Geoprocessing命名空间下的COM接口
        /// </summary>
        public static bool ExecuteWithCOMGeoProcessor(string inputFeatureClass, string whereClause, string pythonScriptPath)
        {
            // 使用COM的IGeoProcessor2接口
            IGeoProcessor2 gp = null;
            
            try
            {
                Console.WriteLine("=== 使用COM IGeoProcessor2接口执行Python脚本 ===");
                
                // 验证脚本文件
                if (!File.Exists(pythonScriptPath))
                {
                    Console.WriteLine("错误：Python脚本不存在 - " + pythonScriptPath);
                    return false;
                }
                
                // 创建GeoProcessorClass实例（COM对象）
                gp = new GeoProcessorClass();
                
                // 设置属性
                gp.OverwriteOutput = true;
                gp.LogHistory = false;
                gp.AddOutputsToMap = false;
                
                // 处理输入要素类路径
                string processedPath = ProcessFeatureClassPath(inputFeatureClass);
                Console.WriteLine("处理后的要素类路径: " + processedPath);
                
                // 设置环境变量（COM方式需要ref参数）
                if (processedPath.Contains(".sde") || processedPath.Contains(".gdb"))
                {
                    string workspace = ExtractWorkspace(processedPath);
                    if (!string.IsNullOrEmpty(workspace))
                    {
                        object ws = workspace;
                        gp.SetEnvironmentValue("workspace", ref ws);
                        Console.WriteLine("设置工作空间: " + workspace);
                    }
                }
                
                // 设置临时工作空间
                object tempFolder = Path.GetTempPath();
                gp.SetEnvironmentValue("scratchWorkspace", ref tempFolder);
                
                // 构建参数
                IVariantArray parameters = new VarArrayClass();
                parameters.Add(processedPath);
                parameters.Add(whereClause);
                
                Console.WriteLine("执行Python脚本: " + pythonScriptPath);
                Console.WriteLine("参数1 (要素类): " + processedPath);
                Console.WriteLine("参数2 (WHERE条件): " + whereClause);
                
                // 执行Python脚本
                IGeoProcessorResult result = gp.Execute(pythonScriptPath, parameters, null);
                
                if (result != null && result.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("=== 执行成功 ===");
                    
                    // 显示结果消息
                    for (int i = 0; i < result.MessageCount; i++)
                    {
                        Console.WriteLine(result.GetMessage(i));
                    }
                    
                    // 获取输出
                    if (result.OutputCount > 0)
                    {
                        object output = result.GetOutput(0);
                        if (output != null)
                        {
                            Console.WriteLine("输出结果: " + output.ToString());
                        }
                    }
                    
                    return true;
                }
                else
                {
                    Console.WriteLine("=== 执行失败 ===");
                    
                    if (result != null)
                    {
                        Console.WriteLine("状态: " + result.Status.ToString());
                        for (int i = 0; i < result.MessageCount; i++)
                        {
                            Console.WriteLine(result.GetMessage(i));
                        }
                    }
                    
                    // 获取GP消息（COM方式）
                    PrintCOMGPMessages(gp);
                    
                    return false;
                }
            }
            catch (System.Runtime.InteropServices.COMException comEx)
            {
                Console.WriteLine("COM异常: " + comEx.Message);
                Console.WriteLine("错误代码: 0x" + comEx.ErrorCode.ToString("X"));
                
                // 常见错误代码解释
                switch (comEx.ErrorCode)
                {
                    case unchecked((int)0x80004005):
                        Console.WriteLine("错误类型: E_FAIL - 一般性失败");
                        break;
                    case unchecked((int)0x80040653):
                        Console.WriteLine("错误类型: E_LICENSE_FAILURE - 许可证错误");
                        break;
                    case unchecked((int)0x80040351):
                        Console.WriteLine("错误类型: E_WORKSPACE_EXTENSION_NOT_FOUND - 工作空间扩展未找到");
                        break;
                }
                
                if (gp != null)
                {
                    PrintCOMGPMessages(gp);
                }
                
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine("异常: " + ex.Message);
                Console.WriteLine("堆栈跟踪: " + ex.StackTrace);
                
                if (gp != null)
                {
                    PrintCOMGPMessages(gp);
                }
                
                return false;
            }
        }
        
        /// <summary>
        /// 方法3：通过工具箱调用（工具已添加到工具箱的情况）
        /// 可以使用托管GP或COM GP
        /// </summary>
        public static bool ExecuteToolboxTool(string inputFeatureClass, string whereClause, string toolboxPath, string toolName)
        {
            Geoprocessor gp = null;
            
            try
            {
                Console.WriteLine("=== 通过工具箱执行工具 ===");
                
                // 验证工具箱文件
                if (!File.Exists(toolboxPath))
                {
                    Console.WriteLine("错误：工具箱文件不存在 - " + toolboxPath);
                    return false;
                }
                
                // 使用托管的Geoprocessor
                gp = new Geoprocessor();
                gp.OverwriteOutput = true;
                
                // 添加工具箱
                gp.AddToolbox(toolboxPath);
                Console.WriteLine("已添加工具箱: " + toolboxPath);
                
                // 处理要素类路径
                string processedPath = ProcessFeatureClassPath(inputFeatureClass);
                
                // 设置环境
                if (processedPath.Contains(".sde") || processedPath.Contains(".gdb"))
                {
                    string workspace = ExtractWorkspace(processedPath);
                    if (!string.IsNullOrEmpty(workspace))
                    {
                        gp.SetEnvironmentValue("workspace", workspace);
                        Console.WriteLine("设置工作空间: " + workspace);
                    }
                }
                
                // 创建参数
                IVariantArray parameters = new VarArrayClass();
                parameters.Add(processedPath);
                parameters.Add(whereClause);
                
                Console.WriteLine("执行工具: " + toolName);
                Console.WriteLine("参数1: " + processedPath);
                Console.WriteLine("参数2: " + whereClause);
                
                // 执行工具
                IGeoProcessorResult result = gp.Execute(toolName, parameters, null);
                
                if (result.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("=== 工具执行成功 ===");
                    
                    for (int i = 0; i < result.MessageCount; i++)
                    {
                        Console.WriteLine(result.GetMessage(i));
                    }
                    
                    return true;
                }
                else
                {
                    Console.WriteLine("=== 工具执行失败 ===");
                    PrintManagedGPMessages(gp);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("错误: " + ex.Message);
                if (gp != null)
                {
                    PrintManagedGPMessages(gp);
                }
                return false;
            }
        }
        
        #region 辅助方法
        
        /// <summary>
        /// 处理要素类路径，确保格式正确
        /// </summary>
        private static string ProcessFeatureClassPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;
            
            // 统一使用反斜杠
            path = path.Replace("/", "\\");
            
            // 移除多余的反斜杠
            while (path.Contains("\\\\"))
            {
                path = path.Replace("\\\\", "\\");
            }
            
            // 对于SDE连接，确保格式正确
            if (path.Contains(".sde"))
            {
                string[] parts = path.Split(new string[] { ".sde" }, StringSplitOptions.None);
                if (parts.Length == 2)
                {
                    path = parts[0] + ".sde" + "\\" + parts[1].TrimStart('\\');
                }
            }
            
            return path;
        }
        
        /// <summary>
        /// 从要素类路径提取工作空间
        /// </summary>
        private static string ExtractWorkspace(string featureClassPath)
        {
            if (string.IsNullOrEmpty(featureClassPath))
                return null;
            
            // 对于SDE连接
            if (featureClassPath.Contains(".sde"))
            {
                int index = featureClassPath.LastIndexOf(".sde") + 4;
                if (index < featureClassPath.Length)
                {
                    return featureClassPath.Substring(0, index);
                }
            }
            
            // 对于文件地理数据库
            if (featureClassPath.Contains(".gdb"))
            {
                int index = featureClassPath.LastIndexOf(".gdb") + 4;
                if (index < featureClassPath.Length)
                {
                    return featureClassPath.Substring(0, index);
                }
            }
            
            // 对于Shapefile
            return Path.GetDirectoryName(featureClassPath);
        }
        
        /// <summary>
        /// 打印托管Geoprocessor的消息
        /// </summary>
        private static void PrintManagedGPMessages(Geoprocessor gp)
        {
            if (gp != null && gp.MessageCount > 0)
            {
                Console.WriteLine("--- Geoprocessor消息 ---");
                for (int i = 0; i < gp.MessageCount; i++)
                {
                    Console.WriteLine(gp.GetMessage(i));
                }
                Console.WriteLine("------------------------");
            }
        }
        
        /// <summary>
        /// 打印COM IGeoProcessor2的消息
        /// </summary>
        private static void PrintCOMGPMessages(IGeoProcessor2 gp)
        {
            if (gp != null)
            {
                try
                {
                    // 获取所有消息
                    object severity = null;
                    string messages = gp.GetMessages(ref severity);
                    if (!string.IsNullOrEmpty(messages))
                    {
                        Console.WriteLine("--- GeoProcessor消息 ---");
                        Console.WriteLine(messages);
                        Console.WriteLine("------------------------");
                    }
                    
                    // 获取错误消息
                    severity = 2; // 错误级别
                    string errors = gp.GetMessages(ref severity);
                    if (!string.IsNullOrEmpty(errors))
                    {
                        Console.WriteLine("--- 错误消息 ---");
                        Console.WriteLine(errors);
                        Console.WriteLine("-----------------");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("获取GP消息时出错: " + ex.Message);
                }
            }
        }
        
        #endregion
    }
    
    /// <summary>
    /// 使用示例
    /// </summary>
    public class UsageExample
    {
        public static void Main(string[] args)
        {
            // 设置参数
            string sdeFile = @"C:\Connections\MyDatabase.sde";
            string featureClass = "GIS.DBO.Roads";
            string inputPath = sdeFile + "\\" + featureClass;
            string whereClause = "STATUS = 'OLD' AND YEAR < 2020";
            string pythonScript = @"H:\WorkFiles\ZTGEO\GPTools\delete_features_safe.py";
            string toolbox = @"H:\WorkFiles\ZTGEO\GPTools\MyOwnTools.tbx";
            
            Console.WriteLine("========================================");
            Console.WriteLine("ArcEngine Geoprocessor使用示例");
            Console.WriteLine("========================================");
            
            // 测试托管的Geoprocessor类
            Console.WriteLine("\n===== 测试1：托管的Geoprocessor类 =====");
            bool result1 = GeoprocessorCorrectUsage.ExecuteWithManagedGP(inputPath, whereClause, pythonScript);
            Console.WriteLine("结果: " + (result1 ? "成功" : "失败"));
            
            // 测试COM的IGeoProcessor2接口
            Console.WriteLine("\n===== 测试2：COM的IGeoProcessor2接口 =====");
            bool result2 = GeoprocessorCorrectUsage.ExecuteWithCOMGeoProcessor(inputPath, whereClause, pythonScript);
            Console.WriteLine("结果: " + (result2 ? "成功" : "失败"));
            
            // 测试工具箱调用
            Console.WriteLine("\n===== 测试3：通过工具箱调用 =====");
            bool result3 = GeoprocessorCorrectUsage.ExecuteToolboxTool(inputPath, whereClause, toolbox, "DeleteFeaturesBySQL");
            Console.WriteLine("结果: " + (result3 ? "成功" : "失败"));
            
            Console.WriteLine("\n按任意键退出...");
            Console.ReadKey();
        }
    }
}


