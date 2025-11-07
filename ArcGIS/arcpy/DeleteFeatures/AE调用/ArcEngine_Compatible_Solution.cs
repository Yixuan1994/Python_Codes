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
    /// ArcEngine调用Python工具的兼容性解决方案
    /// 解决参数传递问题，确保与ArcToolbox调用保持一致
    /// </summary>
    public class CompatibleToolRunner
    {
        /// <summary>
        /// 方法1：通过Geoprocessor调用Python脚本（推荐）
        /// </summary>
        public static bool ExecutePythonTool(string inputFeatureClass, string whereClause, string pythonScriptPath)
        {
            Geoprocessor gp = null;
            
            try
            {
                Console.WriteLine("=== 开始执行Python工具（Geoprocessor方式）===");
                
                // 验证脚本文件
                if (!File.Exists(pythonScriptPath))
                {
                    Console.WriteLine("错误：Python脚本不存在 - " + pythonScriptPath);
                    return false;
                }
                
                // 初始化Geoprocessor
                gp = new Geoprocessor();
                gp.OverwriteOutput = true;
                gp.AddOutputsToMap = false;
                
                // 设置Python脚本路径
                gp.SetEnvironmentValue("scriptWorkspace", Path.GetDirectoryName(pythonScriptPath));
                
                // 处理输入要素类路径
                string processedPath = ProcessFeatureClassPath(inputFeatureClass);
                Console.WriteLine("处理后的要素类路径: " + processedPath);
                
                // 创建参数数组
                IVariantArray parameters = new VarArrayClass();
                parameters.Add(processedPath);
                parameters.Add(whereClause);
                
                // 直接执行Python脚本
                Console.WriteLine("执行Python脚本: " + pythonScriptPath);
                Console.WriteLine("参数1 (要素类): " + processedPath);
                Console.WriteLine("参数2 (WHERE条件): " + whereClause);
                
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
                    
                    // 尝试获取返回值（删除的要素数量）
                    if (result.OutputCount > 0)
                    {
                        object output = result.GetOutput(0);
                        if (output != null)
                        {
                            Console.WriteLine("删除的要素数量: " + output.ToString());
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
                    
                    PrintGPMessages(gp);
                    return false;
                }
            }
            catch (System.Runtime.InteropServices.COMException comEx)
            {
                Console.WriteLine("COM异常: " + comEx.Message);
                Console.WriteLine("错误代码: 0x" + comEx.ErrorCode.ToString("X"));
                
                if (gp != null)
                {
                    PrintGPMessages(gp);
                }
                
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine("异常: " + ex.Message);
                Console.WriteLine("堆栈跟踪: " + ex.StackTrace);
                
                if (gp != null)
                {
                    PrintGPMessages(gp);
                }
                
                return false;
            }
        }
        
        /// <summary>
        /// 方法2：通过工具箱调用（如果脚本已添加到工具箱）
        /// </summary>
        public static bool ExecuteToolboxTool(string inputFeatureClass, string whereClause, string toolboxPath, string toolName)
        {
            Geoprocessor gp = null;
            
            try
            {
                Console.WriteLine("=== 开始执行工具箱工具 ===");
                
                // 验证工具箱文件
                if (!File.Exists(toolboxPath))
                {
                    Console.WriteLine("错误：工具箱文件不存在 - " + toolboxPath);
                    return false;
                }
                
                // 初始化Geoprocessor
                gp = new Geoprocessor();
                gp.OverwriteOutput = true;
                
                // 添加工具箱
                gp.AddToolbox(toolboxPath);
                Console.WriteLine("已添加工具箱: " + toolboxPath);
                
                // 处理要素类路径
                string processedPath = ProcessFeatureClassPath(inputFeatureClass);
                
                // 设置环境
                if (processedPath.Contains(".sde"))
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
                    PrintGPMessages(gp);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("错误: " + ex.Message);
                if (gp != null)
                {
                    PrintGPMessages(gp);
                }
                return false;
            }
        }
        
        /// <summary>
        /// 方法3：通过命令行调用Python（最直接的方式）
        /// </summary>
        public static bool ExecutePythonDirect(string inputFeatureClass, string whereClause, string pythonScriptPath)
        {
            try
            {
                Console.WriteLine("=== 开始执行Python脚本（命令行方式）===");
                
                // 查找ArcGIS Python路径
                string pythonExe = FindArcGISPython();
                if (string.IsNullOrEmpty(pythonExe))
                {
                    Console.WriteLine("错误：无法找到ArcGIS Python");
                    return false;
                }
                
                Console.WriteLine("Python路径: " + pythonExe);
                
                // 处理要素类路径
                string processedPath = ProcessFeatureClassPath(inputFeatureClass);
                
                // 构建命令行参数
                // 注意：需要正确转义引号
                string arguments = string.Format("\"{0}\" \"{1}\" \"{2}\"", 
                    pythonScriptPath, 
                    processedPath, 
                    whereClause.Replace("\"", "\\\""));
                
                Console.WriteLine("执行命令: " + pythonExe + " " + arguments);
                
                // 创建进程
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = pythonExe;
                psi.Arguments = arguments;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                
                // 设置编码为UTF-8以支持中文
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                
                // 执行进程
                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(psi))
                {
                    // 读取输出
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    
                    process.WaitForExit();
                    
                    // 显示输出
                    if (!string.IsNullOrEmpty(output))
                    {
                        Console.WriteLine("输出:");
                        Console.WriteLine(output);
                    }
                    
                    if (!string.IsNullOrEmpty(error))
                    {
                        Console.WriteLine("错误:");
                        Console.WriteLine(error);
                    }
                    
                    // 检查退出码
                    if (process.ExitCode == 0)
                    {
                        Console.WriteLine("=== Python脚本执行成功 ===");
                        return true;
                    }
                    else
                    {
                        Console.WriteLine("=== Python脚本执行失败，退出码: " + process.ExitCode + " ===");
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("执行Python脚本失败: " + ex.Message);
                return false;
            }
        }
        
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
                // 确保SDE文件和要素类之间只有一个反斜杠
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
        /// 查找ArcGIS Python可执行文件
        /// </summary>
        private static string FindArcGISPython()
        {
            // 常见的ArcGIS Python路径
            string[] possiblePaths = new string[]
            {
                @"C:\Python27\ArcGIS10.8\python.exe",
                @"C:\Python27\ArcGIS10.7\python.exe",
                @"C:\Python27\ArcGIS10.6\python.exe",
                @"C:\Python27\ArcGIS10.5\python.exe",
                @"C:\Python27\ArcGIS10.4\python.exe",
                @"C:\Python27\ArcGIS10.3\python.exe",
                @"C:\Python27\ArcGIS10.2\python.exe",
                @"C:\Python27\ArcGIS10.1\python.exe",
                @"C:\Python27\ArcGISx6410.8\python.exe",
                @"C:\Python27\ArcGISx6410.7\python.exe",
                @"C:\Python27\ArcGISx6410.6\python.exe"
            };
            
            foreach (string path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }
            
            // 尝试从环境变量获取
            string pythonHome = Environment.GetEnvironmentVariable("PYTHONHOME");
            if (!string.IsNullOrEmpty(pythonHome))
            {
                string pythonExe = Path.Combine(pythonHome, "python.exe");
                if (File.Exists(pythonExe))
                {
                    return pythonExe;
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// 打印Geoprocessor消息
        /// </summary>
        private static void PrintGPMessages(Geoprocessor gp)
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
            string pythonScript = @"H:\WorkFiles\ZTGEO\GPTools\delete_features_compatible.py";
            string toolbox = @"H:\WorkFiles\ZTGEO\GPTools\MyOwnTools.tbx";
            
            Console.WriteLine("========================================");
            Console.WriteLine("ArcEngine调用Python工具示例");
            Console.WriteLine("========================================");
            
            // 方法1：直接调用Python脚本（推荐）
            Console.WriteLine("\n方法1：通过Geoprocessor调用Python脚本");
            bool result1 = CompatibleToolRunner.ExecutePythonTool(inputPath, whereClause, pythonScript);
            Console.WriteLine("结果: " + (result1 ? "成功" : "失败"));
            
            // 方法2：通过工具箱调用
            Console.WriteLine("\n方法2：通过工具箱调用");
            bool result2 = CompatibleToolRunner.ExecuteToolboxTool(inputPath, whereClause, toolbox, "DeleteFeaturesBySQL");
            Console.WriteLine("结果: " + (result2 ? "成功" : "失败"));
            
            // 方法3：命令行直接调用
            Console.WriteLine("\n方法3：命令行直接调用Python");
            bool result3 = CompatibleToolRunner.ExecutePythonDirect(inputPath, whereClause, pythonScript);
            Console.WriteLine("结果: " + (result3 ? "成功" : "失败"));
            
            Console.WriteLine("\n按任意键退出...");
            Console.ReadKey();
        }
    }
}


