using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.DataSourcesGDB;

namespace ArcEngineGPTools
{
    /// <summary>
    /// 直接执行Python脚本，完全避开Geoprocessor的E_FAIL问题
    /// </summary>
    public class DirectPythonExecutor
    {
        /// <summary>
        /// 方法1：最稳定的命令行执行方式
        /// </summary>
        public static bool ExecuteDeleteFeatures(string featureClassPath, string whereClause)
        {
            try
            {
                Console.WriteLine("========================================");
                Console.WriteLine("直接Python执行方案");
                Console.WriteLine("========================================");
                
                // 1. 查找Python
                string pythonExe = FindArcGISPython();
                if (string.IsNullOrEmpty(pythonExe))
                {
                    Console.WriteLine("错误：无法找到ArcGIS Python");
                    Console.WriteLine("请手动指定Python路径");
                    return false;
                }
                Console.WriteLine("Python路径: " + pythonExe);
                
                // 2. 创建临时Python脚本（避免参数传递问题）
                string tempScript = CreateTempPythonScript(featureClassPath, whereClause);
                if (string.IsNullOrEmpty(tempScript))
                {
                    Console.WriteLine("错误：无法创建临时脚本");
                    return false;
                }
                Console.WriteLine("临时脚本: " + tempScript);
                
                // 3. 执行脚本
                bool result = ExecutePythonScript(pythonExe, tempScript);
                
                // 4. 清理临时文件
                try
                {
                    if (File.Exists(tempScript))
                    {
                        File.Delete(tempScript);
                    }
                }
                catch { }
                
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine("执行失败: " + ex.Message);
                return false;
            }
        }
        
        /// <summary>
        /// 方法2：使用现有Python脚本，通过环境变量传递参数
        /// </summary>
        public static bool ExecuteWithEnvironmentVariables(string featureClassPath, string whereClause, string pythonScriptPath)
        {
            try
            {
                Console.WriteLine("========================================");
                Console.WriteLine("环境变量传参方案");
                Console.WriteLine("========================================");
                
                // 1. 验证脚本
                if (!File.Exists(pythonScriptPath))
                {
                    Console.WriteLine("错误：Python脚本不存在 - " + pythonScriptPath);
                    return false;
                }
                
                // 2. 查找Python
                string pythonExe = FindArcGISPython();
                if (string.IsNullOrEmpty(pythonExe))
                {
                    Console.WriteLine("错误：无法找到ArcGIS Python");
                    return false;
                }
                
                // 3. 创建进程并设置环境变量
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = pythonExe;
                psi.Arguments = "\"" + pythonScriptPath + "\"";
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                
                // 设置编码
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                
                // 通过环境变量传递参数（避免命令行参数的编码问题）
                psi.EnvironmentVariables["GP_PARAM_0"] = featureClassPath;
                psi.EnvironmentVariables["GP_PARAM_1"] = whereClause;
                
                Console.WriteLine("设置环境变量:");
                Console.WriteLine("  GP_PARAM_0 = " + featureClassPath);
                Console.WriteLine("  GP_PARAM_1 = " + whereClause);
                
                // 4. 执行
                using (Process process = Process.Start(psi))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    
                    process.WaitForExit();
                    
                    Console.WriteLine("\n输出:");
                    Console.WriteLine(output);
                    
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
        
        /// <summary>
        /// 创建临时Python脚本（将参数直接写入脚本，避免传参问题）
        /// </summary>
        private static string CreateTempPythonScript(string featureClassPath, string whereClause)
        {
            try
            {
                string tempFile = Path.Combine(Path.GetTempPath(), "delete_features_" + Guid.NewGuid().ToString() + ".py");
                
                // 转义路径中的反斜杠
                string escapedPath = featureClassPath.Replace("\\", "\\\\");
                
                // 转义WHERE条件中的引号
                string escapedWhere = whereClause.Replace("'", "\\'").Replace("\"", "\\\"");
                
                // 创建脚本内容
                StringBuilder script = new StringBuilder();
                script.AppendLine("# -*- coding: utf-8 -*-");
                script.AppendLine("import arcpy");
                script.AppendLine("import sys");
                script.AppendLine("import os");
                script.AppendLine("");
                script.AppendLine("# 设置环境");
                script.AppendLine("arcpy.env.overwriteOutput = True");
                script.AppendLine("");
                script.AppendLine("# 硬编码的参数（避免参数传递问题）");
                script.AppendLine("input_fc = r\"" + featureClassPath + "\"");
                script.AppendLine("where_sql = \"" + whereClause + "\"");
                script.AppendLine("");
                script.AppendLine("print(\"=\"*60)");
                script.AppendLine("print(\"Delete Features Script\")");
                script.AppendLine("print(\"=\"*60)");
                script.AppendLine("print(\"Feature Class: \" + input_fc)");
                script.AppendLine("print(\"WHERE Clause: \" + where_sql)");
                script.AppendLine("");
                script.AppendLine("try:");
                script.AppendLine("    # 验证要素类");
                script.AppendLine("    if not arcpy.Exists(input_fc):");
                script.AppendLine("        print(\"ERROR: Feature class does not exist\")");
                script.AppendLine("        sys.exit(1)");
                script.AppendLine("    ");
                script.AppendLine("    # 获取要素类信息");
                script.AppendLine("    desc = arcpy.Describe(input_fc)");
                script.AppendLine("    print(\"Feature Type: \" + desc.dataType)");
                script.AppendLine("    print(\"Catalog Path: \" + desc.catalogPath)");
                script.AppendLine("    ");
                script.AppendLine("    # 创建临时图层统计");
                script.AppendLine("    print(\"\\nCounting features...\")");
                script.AppendLine("    temp_layer = \"temp_delete_layer\"");
                script.AppendLine("    arcpy.MakeFeatureLayer_management(input_fc, temp_layer, where_sql)");
                script.AppendLine("    result = arcpy.GetCount_management(temp_layer)");
                script.AppendLine("    count = int(result[0])");
                script.AppendLine("    ");
                script.AppendLine("    if count == 0:");
                script.AppendLine("        print(\"No features to delete\")");
                script.AppendLine("        arcpy.Delete_management(temp_layer)");
                script.AppendLine("        sys.exit(0)");
                script.AppendLine("    ");
                script.AppendLine("    print(\"Found \" + str(count) + \" features to delete\")");
                script.AppendLine("    arcpy.Delete_management(temp_layer)");
                script.AppendLine("    ");
                script.AppendLine("    # 获取工作空间");
                script.AppendLine("    workspace = os.path.dirname(desc.catalogPath)");
                script.AppendLine("    ");
                script.AppendLine("    # 判断是否需要编辑会话");
                script.AppendLine("    need_edit = False");
                script.AppendLine("    if \".gdb\" in workspace or \".sde\" in workspace:");
                script.AppendLine("        need_edit = True");
                script.AppendLine("        print(\"Using edit session for workspace: \" + workspace)");
                script.AppendLine("    ");
                script.AppendLine("    # 删除要素");
                script.AppendLine("    print(\"\\nDeleting features...\")");
                script.AppendLine("    deleted = 0");
                script.AppendLine("    ");
                script.AppendLine("    if need_edit:");
                script.AppendLine("        edit = arcpy.da.Editor(workspace)");
                script.AppendLine("        edit.startEditing(False, True)");
                script.AppendLine("        edit.startOperation()");
                script.AppendLine("        ");
                script.AppendLine("        with arcpy.da.UpdateCursor(input_fc, [\"OID@\"], where_sql) as cursor:");
                script.AppendLine("            for row in cursor:");
                script.AppendLine("                cursor.deleteRow()");
                script.AppendLine("                deleted += 1");
                script.AppendLine("                if deleted % 100 == 0:");
                script.AppendLine("                    print(\"  Deleted \" + str(deleted) + \" features...\")");
                script.AppendLine("        ");
                script.AppendLine("        edit.stopOperation()");
                script.AppendLine("        edit.stopEditing(True)");
                script.AppendLine("    else:");
                script.AppendLine("        with arcpy.da.UpdateCursor(input_fc, [\"OID@\"], where_sql) as cursor:");
                script.AppendLine("            for row in cursor:");
                script.AppendLine("                cursor.deleteRow()");
                script.AppendLine("                deleted += 1");
                script.AppendLine("                if deleted % 100 == 0:");
                script.AppendLine("                    print(\"  Deleted \" + str(deleted) + \" features...\")");
                script.AppendLine("    ");
                script.AppendLine("    print(\"\\nSuccessfully deleted \" + str(deleted) + \" features\")");
                script.AppendLine("    print(\"=\"*60)");
                script.AppendLine("    sys.exit(0)");
                script.AppendLine("    ");
                script.AppendLine("except Exception as e:");
                script.AppendLine("    print(\"ERROR: \" + str(e))");
                script.AppendLine("    import traceback");
                script.AppendLine("    traceback.print_exc()");
                script.AppendLine("    sys.exit(1)");
                
                // 写入文件
                File.WriteAllText(tempFile, script.ToString(), Encoding.UTF8);
                
                return tempFile;
            }
            catch (Exception ex)
            {
                Console.WriteLine("创建临时脚本失败: " + ex.Message);
                return null;
            }
        }
        
        /// <summary>
        /// 执行Python脚本
        /// </summary>
        private static bool ExecutePythonScript(string pythonExe, string scriptPath)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = pythonExe;
                psi.Arguments = "\"" + scriptPath + "\"";
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                
                // 设置编码
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                
                Console.WriteLine("\n执行命令:");
                Console.WriteLine(pythonExe + " " + psi.Arguments);
                Console.WriteLine("\n执行中...\n");
                
                using (Process process = Process.Start(psi))
                {
                    // 实时输出
                    process.OutputDataReceived += (sender, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            Console.WriteLine(e.Data);
                        }
                    };
                    
                    process.ErrorDataReceived += (sender, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            Console.WriteLine("[ERROR] " + e.Data);
                        }
                    };
                    
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    
                    process.WaitForExit();
                    
                    return process.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("执行Python脚本失败: " + ex.Message);
                return false;
            }
        }
        
        /// <summary>
        /// 查找ArcGIS Python
        /// </summary>
        private static string FindArcGISPython()
        {
            // 常见的ArcGIS Python位置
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
                @"C:\Python27\ArcGISx6410.7\python.exe"
            };
            
            foreach (string path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }
            
            // 尝试从注册表或环境变量查找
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
            string whereClause = "QXDM='320113'";
            
            Console.WriteLine("========================================");
            Console.WriteLine("测试删除要素 - 直接Python执行");
            Console.WriteLine("========================================");
            Console.WriteLine("要素类: " + featureClass);
            Console.WriteLine("WHERE条件: " + whereClause);
            Console.WriteLine();
            
            // 使用最稳定的方法：创建临时脚本
            bool result = DirectPythonExecutor.ExecuteDeleteFeatures(featureClass, whereClause);
            
            if (result)
            {
                Console.WriteLine("\n========================================");
                Console.WriteLine("执行成功!");
                Console.WriteLine("========================================");
            }
            else
            {
                Console.WriteLine("\n========================================");
                Console.WriteLine("执行失败!");
                Console.WriteLine("========================================");
                
                // 如果失败，尝试环境变量方式
                Console.WriteLine("\n尝试环境变量传参方式...");
                string debugScript = @"H:\WorkFiles\ZTGEO\GPTools\delete_features_debug.py";
                if (File.Exists(debugScript))
                {
                    bool result2 = DirectPythonExecutor.ExecuteWithEnvironmentVariables(
                        featureClass, 
                        whereClause, 
                        debugScript);
                    
                    Console.WriteLine("环境变量方式结果: " + (result2 ? "成功" : "失败"));
                }
            }
            
            Console.WriteLine("\n按任意键退出...");
            Console.ReadKey();
        }
    }
}


