using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ESRI.ArcGIS.esriSystem;
using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.Geoprocessing;
using static System.Net.Mime.MediaTypeNames;

namespace ConsoleApp2
{
    internal class Program
    {
        

        static void Main(string[] args)
        {
            try
            {
                ESRI.ArcGIS.RuntimeManager.Bind(ESRI.ArcGIS.ProductCode.Desktop);


                if (!ZtGeo.AeUtils.LicenseUtils.InitializeArcObjectsLicense())
                {
                    MessageBox.Show("无效的ArcGis Licnese 服务！");
                    System.Windows.Forms.Application.Exit();
                }

                //System.Windows.Forms.Application.Run(new FormMain());
                try
                {
                    Console.WriteLine("获取工作空间......");
                    //IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("172.18.2.50",
                    //                                                                "sde:oracle11g:172.18.2.50/orcl",
                    //                                                                "BDCDJ",
                    //                                                                "Jszrzy_2023001",
                    //                                                                "SDE.DEFAULT");
                    //IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("localhost",
                    //                                                                "sde:oracle11g:localhost/orcl",
                    //                                                                "BDC_DJGL",
                    //                                                                "BDC_DJGL",
                    //                                                                "SDE.DEFAULT");

                    IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("172.18.101.88",
                                                                                    "sde:oracle11g:172.18.101.88/orcl",
                                                                                    "TEST_BDCDJ2",
                                                                                    "TEST_BDCDJ2Apr_2006",
                                                                                    "SDE.DEFAULT");


                    //IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.CreateLocalWorkspace(@"H:\WorkFiles\ZTGEO\江苏地籍数据库建设项目\测试汇交包数据\DjhjPrj\DjhjProject\GPTest.gdb");

                    if (pWks == null)
                    {
                        Console.WriteLine("工作空间获取失败。");
                        ZtGeo.CommonUtils.LogWriter.WriteLog("ITabel删除测试", "工作空间获取失败。");
                        return;
                    }

                    IFeatureClass pFeaCls = ZtGeo.AeUtils.WorkspaceUtils.GetFeatureClass(pWks, "JTTDSYQ_2024_BF");

                    DeleteByGP(pWks, pFeaCls, "1=1");
                    //DeleteByITable(pFeaCls, "1=1");
                    //DeleteBySQL(pWks, pFeaCls, sWhereClause);
                    //ExcuteDeleteByFea(pFeaCls, sWhereClause);
                }
                catch (Exception ex)
                {
                    ZtGeo.CommonUtils.LogWriter.WriteLog(ConstDef.LOG, ex);
                }
            }
            catch
            { }
            //DeleteByGP();

            //DeleteByITable();
        }

        private static void DeleteByGP(IWorkspace pWks, IFeatureClass pFeaCls, string SQLExpression)
        {
            try
            {
                //GPBatchDeleteWithConnection gpTool = new GPBatchDeleteWithConnection();
                DateTime startTime = DateTime.Now;
                Console.WriteLine("--------------------------------------------开始删除--------------------------------------------");
                ZtGeo.CommonUtils.LogWriter.WriteLog(CompatibleToolRunner.LOG, "--------------------------------------------开始删除--------------------------------------------");
                //string result = gpTool.ExecuteBatchDelete(pFeaCls, SQLExpression);

                string sWksFullPath = pWks.Type == esriWorkspaceType.esriRemoteDatabaseWorkspace ?  
                    ZtGeo.AeUtils.WorkspaceUtils.GetCatalogPath((pFeaCls as IDataset).Workspace) : pWks.PathName;

                // 5. 构建正确的路径格式
                // 关键：使用正斜杠或双反斜杠
                string fullPath = sWksFullPath + @"\" + ZtGeo.AeUtils.FeatureClassUtils.GetPureName((pFeaCls as IDataset).Name);
                // 或者: string fullPath = sdeFile + "\\" + featureClass;

                //string toolboxPath = @"H:\WorkFiles\ZTGEO\GPTools\MyOwnTools.tbx";
                string pyFilePath = @"D:\Git\GitHub\Python_Codes\ArcGIS\arcpy\DeleteFeatures\delete_fast_v2.py";
                Console.WriteLine("执行路径: " + fullPath);
                //bool bSuccess = GeoprocessorCorrectUsage.ExecuteToolboxTool(fullPath, SQLExpression, toolboxPath, "DeleteFeaturesByCursor");

                bool bSuccess = CompatibleToolRunner.ExecutePythonDirect(fullPath, SQLExpression, pyFilePath);
                //bool bSuccess = DirectPythonExecutor.ExecuteWithEnvironmentVariables(fullPath, SQLExpression, pyFilePath);

                string result = bSuccess ? "执行成功" : "执行失败";
                //string result = gpTool.Execute(fullPath, SQLExpression) ? "执行成功" : "执行失败";
                Console.WriteLine(result);
                ZtGeo.CommonUtils.LogWriter.WriteLog(CompatibleToolRunner.LOG, result);
                DateTime endTime = DateTime.Now;
                TimeSpan timeSpan = endTime - startTime;
                ZtGeo.CommonUtils.LogWriter.WriteLog(CompatibleToolRunner.LOG, $"耗时：{timeSpan.Hours}:{timeSpan.Minutes}:{timeSpan.Seconds}");
                Console.WriteLine("--------------------------------------------删除结束--------------------------------------------");
                ZtGeo.CommonUtils.LogWriter.WriteLog(CompatibleToolRunner.LOG, "--------------------------------------------删除结束--------------------------------------------");
            }
            catch (Exception ex)
            {
                Console.WriteLine("错误: " + ex.Message);
                ZtGeo.CommonUtils.LogWriter.WriteLog("GP执行测试", ex);
            }
        }

        //private static void DeleteBySQL(IWorkspace pWks, IFeatureClass pFeaCls, string SQLExpress)
        //{
        //    DateTime startTime = DateTime.Now;
        //    ZtGeo.CommonUtils.LogWriter.WriteLog(LOG, "--------------------------------------------开始删除--------------------------------------------");
        //    Console.WriteLine("--------------------------------------------开始删除--------------------------------------------");
        //    Console.WriteLine($"开始时间：{startTime}");

        //    DeleteBySQL deleteBySQL = new DeleteBySQL()
        //    {
        //        Wks = pWks,
        //        FeaCls = pFeaCls,
        //        FeaClsName = (pFeaCls as IDataset).Name,
        //        WhereClauseExpress = SQLExpress
        //    };

        //    deleteBySQL.Exucte();
        //    DateTime endTime = DateTime.Now;
        //    Console.WriteLine($"结束时间：{endTime}");
        //    ZtGeo.CommonUtils.LogWriter.WriteLog(LOG, $"耗时：{(endTime - startTime)}");
        //    ZtGeo.CommonUtils.LogWriter.WriteLog(LOG, "--------------------------------------------删除结束--------------------------------------------");
        //    Console.WriteLine("--------------------------------------------删除结束--------------------------------------------");
        //}


        private static void DeleteByITable(IFeatureClass pFeaCls, string SQLExpress)
        {
            try
            {
                DateTime startTime = DateTime.Now;
                ZtGeo.CommonUtils.LogWriter.WriteLog(DeleteTableUtils.LOG, "--------------------------------------------开始删除--------------------------------------------");
                Console.WriteLine("--------------------------------------------开始删除--------------------------------------------");
                DeleteTableUtils deleteByITable = new DeleteTableUtils();
                //bool bIsSuccess = deleteByITable.DeleteFea(pFeaCls, sQXDM);
                bool bIsSuccess = deleteByITable.DeleteAllFea(pFeaCls, SQLExpress);
                DateTime endTime = DateTime.Now;
                TimeSpan timeSpan = endTime - startTime;
                ZtGeo.CommonUtils.LogWriter.WriteLog(DeleteTableUtils.LOG, $"耗时：{timeSpan.Hours}:{timeSpan.Minutes}:{timeSpan.Seconds}");
                ZtGeo.CommonUtils.LogWriter.WriteLog(DeleteTableUtils.LOG, "--------------------------------------------删除结束--------------------------------------------");
                Console.WriteLine("--------------------------------------------删除结束--------------------------------------------");
            }
            catch (Exception ex)
            {
                ZtGeo.CommonUtils.LogWriter.WriteLog("ITabel删除测试", ex);
            }
            finally
            { }
        }

        //private static void ExcuteDeleteByFea(IFeatureClass pFeaCls, string SQLExpress)
        //{
        //    DateTime startTime = DateTime.Now;
        //    ZtGeo.CommonUtils.LogWriter.WriteLog(LOG, "--------------------------------------------开始删除--------------------------------------------");
        //    Console.WriteLine("--------------------------------------------开始删除--------------------------------------------");
        //    Console.WriteLine($"开始时间：{startTime}");
        //    //DeleteByITable(pFeaCls);

        //    DeleteByFea deleteByFea = new DeleteByFea()
        //    {
        //        FeaCls = pFeaCls,
        //        WhereClauseExpress = SQLExpress
        //    };

        //    bool bIsSuccess = deleteByFea.Excute();
        //    DateTime endTime = DateTime.Now;
        //    Console.WriteLine($"结束时间：{endTime}");
        //    ZtGeo.CommonUtils.LogWriter.WriteLog(LOG, $"耗时：{(endTime - startTime)}");
        //    ZtGeo.CommonUtils.LogWriter.WriteLog(LOG, "--------------------------------------------删除结束--------------------------------------------");
        //    Console.WriteLine("--------------------------------------------删除结束--------------------------------------------");
        //}
    }
}
