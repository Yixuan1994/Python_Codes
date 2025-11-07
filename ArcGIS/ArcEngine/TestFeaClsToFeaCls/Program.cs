using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ESRI.ArcGIS.esriSystem;
using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.Geoprocessing;

namespace TestFeaClsToFeaCls
{
    static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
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

                Console.WriteLine("获取工作空间......");
                //IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("172.18.2.50",
                //                                                                "sde:oracle11g:172.18.2.50/orcl",
                //                                                                "BDCDJ",
                //                                                                "Jszrzy_2023001",
                //                                                                "SDE.DEFAULT");
                IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("localhost",
                                                                                "sde:oracle11g:localhost/orcl",
                                                                                "BDC_DJGL",
                                                                                "BDC_DJGL",
                                                                                "SDE.DEFAULT");

                //IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.OpenSdeWorkspace("172.18.101.88",
                //                                                                "sde:oracle11g:172.18.101.88/orcl",
                //                                                                "TEST_BDCDJ",
                //                                                                "TEST_BDCDJApr_2006",
                //                                                                "SDE.DEFAULT");


                //IWorkspace pWks = ZtGeo.AeUtils.WorkspaceUtils.CreateLocalWorkspace(@"H:\WorkFiles\ZTGEO\江苏地籍数据库建设项目\测试汇交包数据\DjhjPrj\DjhjProject\GPTest.gdb");

                IFeatureClass pFeaCls = ZtGeo.AeUtils.WorkspaceUtils.GetFeatureClass(pWks, "ZD_JSYDSYQ_DB");
                IWorkspace pOutputWks = ZtGeo.AeUtils.WorkspaceUtils.CreateLocalWorkspace(@"H:\WorkFiles\ZTGEO\江苏地籍数据库建设项目\测试汇交包数据\DjhjPrj\DjhjProject\CopyFeaClsTest.gdb");
                ConvertFeaCls(pFeaCls, pOutputWks, "ZD_JSYDSYQ_DB_Convert");
                //ExcuteGP(pFeaCls, pOutputWks, "ZD_JSYDSYQ_DB_GP");
            }
            catch (Exception e)
            { }
        }

        /// <summary>
        /// 调用ConvertFeatureClass
        /// </summary>
        /// <param name="pSrcFeaCls"></param>
        /// <param name="pOutputWks"></param>
        /// <param name="outputFeaClsName"></param>
        private static void ConvertFeaCls(IFeatureClass pSrcFeaCls, IWorkspace pOutputWks, string outputFeaClsName)
        {
            try
            {
                string sMsg = "--------------------------------------------开始执行--------------------------------------------";
                DateTime startTime = DateTime.Now;
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
                IFeatureClass pOutputFeaCls = ConvertFeaClsUtils.ConvertFeatureClass(pSrcFeaCls,
                                                                                           pOutputWks,
                                                                                           null,
                                                                                           outputFeaClsName,
                                                                                           new QueryFilter()
                                                                                           {
                                                                                               WhereClause = "1=1"
                                                                                           },
                                                                                           pSrcFeaCls.Fields);
                if (pOutputFeaCls != null)
                {
                    sMsg = "执行成功";
                }
                else
                {
                    sMsg = "执行失败";
                }

                DateTime endTime = DateTime.Now;
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
                TimeSpan timeSpan = endTime - startTime;
                sMsg = $"耗时：{timeSpan.Hours}:{timeSpan.Minutes}:{timeSpan.Seconds}";
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
                sMsg = "--------------------------------------------执行结束--------------------------------------------";
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
            }
            catch (Exception e)
            {
                CommonFun.WriteException(e, ConstDef.CONVERT_LOG);
            }
        }

        /// <summary>
        /// 执行GP
        /// </summary>
        /// <param name="pSrcFeaCls"></param>
        /// <param name="pOutputWks"></param>
        /// <param name="outputFeaClsName"></param>
        private static void ExcuteGP(IFeatureClass pSrcFeaCls, IWorkspace pOutputWks, string outputFeaClsName)
        {
            try
            {
                string sMsg = "--------------------------------------------开始执行--------------------------------------------";
                DateTime startTime = DateTime.Now;
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
                string sWksPath = pOutputWks.Type == esriWorkspaceType.esriRemoteDatabaseWorkspace ?
                    ZtGeo.AeUtils.WorkspaceUtils.GetCatalogPath(pOutputWks) : pOutputWks.PathName;
                bool bIsSuccess = GpRunner.ExcuteFeaClsToFeaCls(pSrcFeaCls, sWksPath, outputFeaClsName, "1=1");
                if (bIsSuccess)
                {
                    sMsg = "执行成功";
                }
                else
                {
                    sMsg = "执行失败";
                }

                DateTime endTime = DateTime.Now;
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
                TimeSpan timeSpan = endTime - startTime;
                sMsg = $"耗时：{timeSpan.Hours}:{timeSpan.Minutes}:{timeSpan.Seconds}";
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
                sMsg = "--------------------------------------------执行结束--------------------------------------------";
                CommonFun.WriteLog(sMsg, ConstDef.CONVERT_LOG);
            }
            catch (Exception e)
            {
                CommonFun.WriteException(e, ConstDef.CONVERT_LOG);
            }
        }
    }
}
