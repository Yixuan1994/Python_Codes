using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;

namespace PythonDirectCall
{
    /// <summary>
    /// 不依赖ArcEngine，直接调用Python脚本
    /// </summary>
    public class PythonDirectCaller
    {
        /// <summary>
        /// 方法1：通过命令行参数调用Python脚本
        /// </summary>
        public static bool CallPythonWithArguments(string pythonExe, string scriptPath, string featureClass, string whereClause)
        {
            try
            {
                Console.WriteLine("========================================");
                Console.WriteLine("C#直接调用Python脚本（命令行参数方式）");
                Console.WriteLine("========================================");
                
                // 验证文件存在
                if (!File.Exists(pythonExe))
                {
                    Console.WriteLine($"错误：Python.exe不存在: {pythonExe}");
                    return false;
                }
                
                if (!File.Exists(scriptPath))
                {
                    Console.WriteLine($"错误：Python脚本不存在: {scriptPath}");
                    return false;
                }
                
                // 构建命令行参数
                // 注意：需要正确处理引号
                StringBuilder arguments = new StringBuilder();
                arguments.Append($"\"{scriptPath}\" ");
                arguments.Append($"\"{featureClass}\" ");
                arguments.Append($"\"{whereClause}\"");
                
                Console.WriteLine($"Python路径: {pythonExe}");
                Console.WriteLine($"脚本路径: {scriptPath}");
                Console.WriteLine($"参数: {arguments}");
                Console.WriteLine();
                
                // 创建进程
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = pythonExe,
                    Arguments = arguments.ToString(),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    // 设置编码，支持中文
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                
                // 启动进程
                using (Process process = Process.Start(psi))
                {
                    // 读取输出
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    
                    // 等待进程结束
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
                    
                    // 根据退出码判断是否成功
                    bool success = process.ExitCode == 0;
                    Console.WriteLine($"\n执行{(success ? "成功" : "失败")}，退出码: {process.ExitCode}");
                    
                    return success;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"执行异常: {ex.Message}");
                Console.WriteLine($"堆栈: {ex.StackTrace}");
                return false;
            }
        }
        
        /// <summary>
        /// 方法2：通过环境变量传递参数（避免命令行编码问题）
        /// </summary>
        public static bool CallPythonWithEnvironment(string pythonExe, string scriptPath, Dictionary<string, string> parameters)
        {
            try
            {
                Console.WriteLine("========================================");
                Console.WriteLine("C#直接调用Python脚本（环境变量方式）");
                Console.WriteLine("========================================");
                
                // 验证文件
                if (!File.Exists(pythonExe))
                {
                    Console.WriteLine($"错误：Python.exe不存在: {pythonExe}");
                    return false;
                }
                
                if (!File.Exists(scriptPath))
                {
                    Console.WriteLine($"错误：Python脚本不存在: {scriptPath}");
                    return false;
                }
                
                // 创建进程
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = pythonExe,
                    Arguments = $"\"{scriptPath}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                
                // 通过环境变量传递参数
                Console.WriteLine("设置环境变量:");
                foreach (var param in parameters)
                {
                    psi.EnvironmentVariables[param.Key] = param.Value;
                    Console.WriteLine($"  {param.Key} = {param.Value}");
                }
                
                Console.WriteLine();
                
                // 启动进程
                using (Process process = Process.Start(psi))
                {
                    // 实时输出（可选）
                    process.OutputDataReceived += (sender, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                            Console.WriteLine(e.Data);
                    };
                    
                    process.ErrorDataReceived += (sender, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                            Console.WriteLine($"[错误] {e.Data}");
                    };
                    
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    
                    process.WaitForExit();
                    
                    bool success = process.ExitCode == 0;
                    Console.WriteLine($"\n执行{(success ? "成功" : "失败")}，退出码: {process.ExitCode}");
                    
                    return success;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"执行异常: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// 方法3：创建临时配置文件传递参数（最稳定）
        /// </summary>
        public static bool CallPythonWithConfigFile(string pythonExe, string scriptPath, string featureClass, string whereClause)
        {
            string configFile = null;
            
            try
            {
                Console.WriteLine("========================================");
                Console.WriteLine("C#直接调用Python脚本（配置文件方式）");
                Console.WriteLine("========================================");
                
                // 创建临时配置文件
                configFile = Path.Combine(Path.GetTempPath(), $"config_{Guid.NewGuid()}.txt");
                
                // 写入配置（使用简单的格式，避免JSON编码问题）
                using (StreamWriter writer = new StreamWriter(configFile, false, Encoding.UTF8))
                {
                    writer.WriteLine($"FEATURE_CLASS={featureClass}");
                    writer.WriteLine($"WHERE_CLAUSE={whereClause}");
                }
                
                Console.WriteLine($"配置文件: {configFile}");
                Console.WriteLine($"要素类: {featureClass}");
                Console.WriteLine($"WHERE条件: {whereClause}");
                Console.WriteLine();
                
                // 调用Python脚本，传递配置文件路径
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = pythonExe,
                    Arguments = $"\"{scriptPath}\" \"{configFile}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                
                using (Process process = Process.Start(psi))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    
                    process.WaitForExit();
                    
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
                    
                    return process.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"执行异常: {ex.Message}");
                return false;
            }
            finally
            {
                // 清理临时文件
                if (!string.IsNullOrEmpty(configFile) && File.Exists(configFile))
                {
                    try
                    {
                        File.Delete(configFile);
                    }
                    catch { }
                }
            }
        }
        
        /// <summary>
        /// 查找ArcGIS的Python路径
        /// </summary>
        public static string FindArcGISPython()
        {
            // ArcGIS 10.x的Python路径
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
                    Console.WriteLine($"找到Python: {path}");
                    return path;
                }
            }
            
            // 从环境变量查找
            string pythonHome = Environment.GetEnvironmentVariable("PYTHONHOME");
            if (!string.IsNullOrEmpty(pythonHome))
            {
                string pythonExe = Path.Combine(pythonHome, "python.exe");
                if (File.Exists(pythonExe))
                {
                    Console.WriteLine($"从环境变量找到Python: {pythonExe}");
                    return pythonExe;
                }
            }
            
            Console.WriteLine("警告：未找到ArcGIS Python，请手动指定路径");
            return null;
        }
    }
    
    /// <summary>
    /// 测试程序
    /// </summary>
    public class Program
    {
        static void Main(string[] args)
        {
            // 参数设置
            string featureClass = @"H:\WorkFiles\ZTGEO\江苏地籍数据库建设项目\测试汇交包数据\DjhjPrj\DjhjProject\GPTest.gdb\ZD_JSYDSYQ_DB";
            string whereClause = "QXDM='320113'";
            string scriptPath = @"H:\WorkFiles\ZTGEO\GPTools\delete_features_safe.py";
            
            // 查找Python
            string pythonExe = PythonDirectCaller.FindArcGISPython();
            if (string.IsNullOrEmpty(pythonExe))
            {
                // 如果找不到，手动指定
                pythonExe = @"C:\Python27\ArcGIS10.8\python.exe";
                Console.WriteLine($"使用指定的Python路径: {pythonExe}");
            }
            
            Console.WriteLine("========================================");
            Console.WriteLine("测试C#直接调用Python脚本");
            Console.WriteLine("========================================\n");
            
            // 测试方法1：命令行参数
            Console.WriteLine("测试1：命令行参数方式");
            bool result1 = PythonDirectCaller.CallPythonWithArguments(
                pythonExe, 
                scriptPath, 
                featureClass, 
                whereClause
            );
            Console.WriteLine($"结果: {(result1 ? "成功" : "失败")}\n");
            
            // 测试方法2：环境变量
            if (!result1)
            {
                Console.WriteLine("测试2：环境变量方式");
                var parameters = new Dictionary<string, string>
                {
                    { "GP_PARAM_0", featureClass },
                    { "GP_PARAM_1", whereClause }
                };
                
                bool result2 = PythonDirectCaller.CallPythonWithEnvironment(
                    pythonExe,
                    scriptPath,
                    parameters
                );
                Console.WriteLine($"结果: {(result2 ? "成功" : "失败")}\n");
            }
            
            // 测试方法3：配置文件
            if (!result1)
            {
                Console.WriteLine("测试3：配置文件方式");
                // 需要修改Python脚本支持从配置文件读取参数
                string configScriptPath = @"H:\WorkFiles\ZTGEO\GPTools\delete_features_config.py";
                if (File.Exists(configScriptPath))
                {
                    bool result3 = PythonDirectCaller.CallPythonWithConfigFile(
                        pythonExe,
                        configScriptPath,
                        featureClass,
                        whereClause
                    );
                    Console.WriteLine($"结果: {(result3 ? "成功" : "失败")}\n");
                }
            }
            
            Console.WriteLine("\n按任意键退出...");
            Console.ReadKey();
        }
    }
}


