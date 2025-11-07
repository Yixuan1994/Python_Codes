using System;
using System.IO;
using System.Text;
using ESRI.ArcGIS.Geoprocessor;
using ESRI.ArcGIS.Geoprocessing;
using ESRI.ArcGIS.esriSystem;

namespace ArcEngineGPTools
{
    /// <summary>
    /// 修复版：正确处理中文路径和特殊字符
    /// </summary>
    public class ExecuteToolboxFixed
    {
        /// <summary>
        /// 执行工具箱中的工具（处理中文路径和特殊字符）
        /// </summary>
        public static bool ExecuteToolWithDebug(
            string inputFeatureClass, 
            string whereClause, 
            string toolboxPath, 
            string toolName)
        {
            Geoprocessor gp = null;
            
            try
            {
                Console.WriteLine("========================================");
                Console.WriteLine("执行工具箱工具 - 调试版本");
                Console.WriteLine("========================================");
                
                // 1. 验证工具箱
                if (!File.Exists(toolboxPath))
                {
                    Console.WriteLine("错误：工具箱不存在 - " + toolboxPath);
                    return false;
                }
                Console.WriteLine("工具箱路径: " + toolboxPath);
                Console.WriteLine("工具名称: " + toolName);
                
                // 2. 显示输入参数
                Console.WriteLine("\n输入参数:");
                Console.WriteLine("  要素类: " + inputFeatureClass);
                Console.WriteLine("  WHERE条件: " + whereClause);
                
                // 3. 初始化Geoprocessor
                gp = new Geoprocessor();
                gp.OverwriteOutput = true;
                gp.AddOutputsToMap = false;
                
                // 4. 添加工具箱
                try
                {
                    gp.AddToolbox(toolboxPath);
                    Console.WriteLine("\n成功添加工具箱");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("添加工具箱失败: " + ex.Message);
                    return false;
                }
                
                // 5. 设置环境变量
                SetupEnvironment(gp, inputFeatureClass);
                
                // 6. 创建参数 - 关键：正确处理参数
                IVariantArray parameters = CreateParameters(inputFeatureClass, whereClause);
                
                // 7. 显示最终参数
                Console.WriteLine("\n传递给工具的参数:");
                for (int i = 0; i < parameters.Count; i++)
                {
                    object param = parameters.get_Element(i);
                    Console.WriteLine("  参数[" + i + "]: " + (param != null ? param.ToString() : "null"));
                }
                
                // 8. 执行工具
                Console.WriteLine("\n开始执行工具: " + toolName);
                IGeoProcessorResult result = gp.Execute(toolName, parameters, null);
                
                // 9. 检查结果
                if (result != null && result.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("\n=== 执行成功 ===");
                    
                    // 显示所有消息
                    for (int i = 0; i < result.MessageCount; i++)
                    {
                        Console.WriteLine(result.GetMessage(i));
                    }
                    
                    return true;
                }
                else
                {
                    Console.WriteLine("\n=== 执行失败 ===");
                    
                    if (result != null)
                    {
                        Console.WriteLine("状态: " + result.Status.ToString());
                        
                        // 显示结果消息
                        for (int i = 0; i < result.MessageCount; i++)
                        {
                            Console.WriteLine(result.GetMessage(i));
                        }
                    }
                    
                    // 显示GP消息
                    PrintGPMessages(gp);
                    
                    return false;
                }
            }
            catch (System.Runtime.InteropServices.COMException comEx)
            {
                Console.WriteLine("\nCOM异常:");
                Console.WriteLine("  错误代码: 0x" + comEx.ErrorCode.ToString("X"));
                Console.WriteLine("  消息: " + comEx.Message);
                
                if (gp != null)
                {
                    PrintGPMessages(gp);
                }
                
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine("\n异常: " + ex.Message);
                Console.WriteLine("堆栈: " + ex.StackTrace);
                
                if (gp != null)
                {
                    PrintGPMessages(gp);
                }
                
                return false;
            }
        }
        
        /// <summary>
        /// 方法2：直接执行Python脚本（避免工具箱参数问题）
        /// </summary>
        public static bool ExecutePythonScriptDirect(
            string inputFeatureClass,
            string whereClause,
            string pythonScriptPath)
        {
            Geoprocessor gp = null;
            
            try
            {
                Console.WriteLine("========================================");
                Console.WriteLine("直接执行Python脚本");
                Console.WriteLine("========================================");
                
                // 验证脚本
                if (!File.Exists(pythonScriptPath))
                {
                    Console.WriteLine("错误：Python脚本不存在 - " + pythonScriptPath);
                    return false;
                }
                
                // 初始化Geoprocessor
                gp = new Geoprocessor();
                gp.OverwriteOutput = true;
                gp.AddOutputsToMap = false;
                
                // 设置环境
                SetupEnvironment(gp, inputFeatureClass);
                
                // 创建参数
                IVariantArray parameters = CreateParameters(inputFeatureClass, whereClause);
                
                Console.WriteLine("\n执行脚本: " + pythonScriptPath);
                Console.WriteLine("参数1: " + inputFeatureClass);
                Console.WriteLine("参数2: " + whereClause);
                
                // 直接执行Python脚本
                IGeoProcessorResult result = gp.Execute(pythonScriptPath, parameters, null);
                
                if (result != null && result.Status == esriJobStatus.esriJobSucceeded)
                {
                    Console.WriteLine("\n=== 执行成功 ===");
                    
                    for (int i = 0; i < result.MessageCount; i++)
                    {
                        Console.WriteLine(result.GetMessage(i));
                    }
                    
                    return true;
                }
                else
                {
                    Console.WriteLine("\n=== 执行失败 ===");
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
        /// 方法3：使用命令行执行（最直接，避免所有GP问题）
        /// </summary>
        public static bool ExecuteViaCommandLine(
            string inputFeatureClass,
            string whereClause,
            string pythonScriptPath)
        {
            try
            {
                Console.WriteLine("========================================");
                Console.WriteLine("通过命令行执行Python");
                Console.WriteLine("========================================");
                
                // 查找Python
                string pythonExe = FindArcGISPython();
                if (string.IsNullOrEmpty(pythonExe))
                {
                    Console.WriteLine("错误：无法找到ArcGIS Python");
                    return false;
                }
                
                Console.WriteLine("Python路径: " + pythonExe);
                
                // 构建命令行参数
                // 注意：需要正确处理引号和中文
                StringBuilder args = new StringBuilder();
                args.AppendFormat("\"{0}\" ", pythonScriptPath);
                args.AppendFormat("\"{0}\" ", inputFeatureClass);
                args.AppendFormat("\"{0}\"", whereClause);
                
                Console.WriteLine("命令行: " + pythonExe);
                Console.WriteLine("参数: " + args.ToString());
                
                // 创建进程
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = pythonExe;
                psi.Arguments = args.ToString();
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                
                // 设置编码支持中文
                psi.StandardOutputEncoding = Encoding.GetEncoding("GB2312"); // 或使用UTF8
                psi.StandardErrorEncoding = Encoding.GetEncoding("GB2312");
                
                // 执行
                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(psi))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    
                    process.WaitForExit();
                    
                    if (!string.IsNullOrEmpty(output))
                    {
                        Console.WriteLine("\n输出:");
                        Console.WriteLine(output);
                    }
                    
                    if (!string.IsNullOrEmpty(error))
                    {
                        Console.WriteLine("\n错误:");
                        Console.WriteLine(error);
                    }
                    
                    return process.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("执行失败: " + ex.Message);
                return false;
            }
        }
        
        #region 辅助方法
        
        /// <summary>
        /// 设置环境变量
        /// </summary>
        private static void SetupEnvironment(Geoprocessor gp, string featureClassPath)
        {
            try
            {
                // 提取工作空间
                string workspace = ExtractWorkspace(featureClassPath);
                if (!string.IsNullOrEmpty(workspace))
                {
                    gp.SetEnvironmentValue("workspace", workspace);
                    Console.WriteLine("设置工作空间: " + workspace);
                }
                
                // 设置临时工作空间
                string tempFolder = Path.GetTempPath();
                gp.SetEnvironmentValue("scratchWorkspace", tempFolder);
                
                // 其他有用的环境设置
                gp.SetEnvironmentValue("overwriteOutput", "true");
            }
            catch (Exception ex)
            {
                Console.WriteLine("设置环境变量时出错: " + ex.Message);
            }
        }
        
        /// <summary>
        /// 创建参数数组
        /// </summary>
        private static IVariantArray CreateParameters(string inputFeatureClass, string whereClause)
        {
            IVariantArray parameters = new VarArrayClass();
            
            // 参数1：要素类路径
            // 确保路径格式正确
            string processedPath = ProcessPath(inputFeatureClass);
            parameters.Add(processedPath);
            
            // 参数2：WHERE条件
            // 保持原样，不要修改引号
            parameters.Add(whereClause);
            
            return parameters;
        }
        
        /// <summary>
        /// 处理路径
        /// </summary>
        private static string ProcessPath(string path)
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
            
            return path;
        }
        
        /// <summary>
        /// 提取工作空间
        /// </summary>
        private static string ExtractWorkspace(string featureClassPath)
        {
            if (string.IsNullOrEmpty(featureClassPath))
                return null;
            
            // 文件地理数据库
            if (featureClassPath.Contains(".gdb"))
            {
                int index = featureClassPath.IndexOf(".gdb") + 4;
                if (index <= featureClassPath.Length)
                {
                    return featureClassPath.Substring(0, index);
                }
            }
            
            // SDE连接
            if (featureClassPath.Contains(".sde"))
            {
                int index = featureClassPath.IndexOf(".sde") + 4;
                if (index <= featureClassPath.Length)
                {
                    return featureClassPath.Substring(0, index);
                }
            }
            
            // Shapefile
            return Path.GetDirectoryName(featureClassPath);
        }
        
        /// <summary>
        /// 查找ArcGIS Python
        /// </summary>
        private static string FindArcGISPython()
        {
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
                @"C:\Python27\ArcGISx6410.8\python.exe"
            };
            
            foreach (string path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// 打印GP消息
        /// </summary>
        private static void PrintGPMessages(Geoprocessor gp)
        {
            if (gp != null && gp.MessageCount > 0)
            {
                Console.WriteLine("\n--- Geoprocessor消息 ---");
                for (int i = 0; i < gp.MessageCount; i++)
                {
                    Console.WriteLine(gp.GetMessage(i));
                }
                Console.WriteLine("------------------------");
            }
        }
        
        #endregion
    }
    
    /// <summary>
    /// 测试程序
    /// </summary>
    public class TestProgram
    {
        public static void Main(string[] args)
        {
            // 您的实际参数
            string featureClass = @"H:\WorkFiles\ZTGEO\江苏地籍数据库建设项目\测试汇交包数据\DjhjPrj\DjhjProject\GPTest.gdb\ZD_JSYDSYQ_DB";
            string whereClause = "QXDM='320113'";  // 注意：这里使用单引号
            string toolbox = @"H:\WorkFiles\ZTGEO\GPTools\MyOwnTools.tbx";
            string toolName = "DeleteFeaturesByCursor";
            string pythonScript = @"H:\WorkFiles\ZTGEO\GPTools\delete_features_debug.py";
            
            Console.WriteLine("========================================");
            Console.WriteLine("测试删除要素工具");
            Console.WriteLine("========================================");
            
            // 方法1：通过工具箱
            Console.WriteLine("\n测试1：通过工具箱执行");
            bool result1 = ExecuteToolboxFixed.ExecuteToolWithDebug(
                featureClass, 
                whereClause, 
                toolbox, 
                toolName);
            Console.WriteLine("结果: " + (result1 ? "成功" : "失败"));
            
            // 如果工具箱失败，尝试直接执行脚本
            if (!result1)
            {
                Console.WriteLine("\n测试2：直接执行Python脚本");
                bool result2 = ExecuteToolboxFixed.ExecutePythonScriptDirect(
                    featureClass,
                    whereClause,
                    pythonScript);
                Console.WriteLine("结果: " + (result2 ? "成功" : "失败"));
                
                // 如果还是失败，尝试命令行
                if (!result2)
                {
                    Console.WriteLine("\n测试3：通过命令行执行");
                    bool result3 = ExecuteToolboxFixed.ExecuteViaCommandLine(
                        featureClass,
                        whereClause,
                        pythonScript);
                    Console.WriteLine("结果: " + (result3 ? "成功" : "失败"));
                }
            }
            
            Console.WriteLine("\n按任意键退出...");
            Console.ReadKey();
        }
    }
}


