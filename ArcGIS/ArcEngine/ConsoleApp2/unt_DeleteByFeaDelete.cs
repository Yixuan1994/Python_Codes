using ESRI.ArcGIS.Geodatabase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ConsoleApp2
{
    /// <summary>
    /// 按要素删除
    /// </summary>
    public class DeleteByFea
    {
        /// <summary>
        /// 被操作要素类
        /// </summary>
        private IFeatureClass m_FeaCls;
        public IFeatureClass FeaCls { set => m_FeaCls = value; }

        /// <summary>
        /// where条件表达式
        /// </summary>
        private string m_WhereClauseExpress;
        public string WhereClauseExpress { set => m_WhereClauseExpress = value; }

        /// <summary>
        /// 执行
        /// </summary>
        public bool Excute()
        {
            IQueryFilter pQF = null;
            IFeatureCursor pFeaCur = null;
            List<int> lstOid = null;
            try
            {
                pQF = new QueryFilterClass();
                pQF.WhereClause = m_WhereClauseExpress;
                lstOid = new List<int>();
                pFeaCur = m_FeaCls.Search(pQF, true);
                IFeature pFeature = null;
                Console.WriteLine($"执行OID查询：{m_WhereClauseExpress}");
                while ((pFeature = pFeaCur.NextFeature()) != null)
                {
                    lstOid.Add(pFeature.OID);
                }

                ESRI.ArcGIS.ADF.ComReleaser.ReleaseCOMObject(pQF);
                pQF = null;

                ESRI.ArcGIS.ADF.ComReleaser.ReleaseCOMObject(pFeaCur);
                pFeaCur = null;

                //// 删除
                int iCount = 0;
                int iTotal = lstOid.Count;
                foreach (int iOid in lstOid)
                {
                    iCount++;
                    if (iCount % 100 == 0)
                    {
                        Console.WriteLine($"当前已删除{iCount},共{iTotal}");
                    }

                    IFeature pDelFea = m_FeaCls.GetFeature(iOid);
                    pDelFea.Delete();
                }
                //lstOid.ForEach(iOid =>
                //{
                //    iCount++;
                //    if (iCount % 1000 == 0)
                //    {
                //        Console.WriteLine($"当前已导入{iCount},共{iTotal}");
                //    }

                //    IFeature pDelFea = m_FeaCls.GetFeature(iOid);
                //    pDelFea.Delete();
                //});

                return true;
            }
            catch (Exception e)
            {
                ZtGeo.CommonUtils.LogWriter.WriteLog(ConstDef.LOG, e);
                return false;
            }
            finally
            {
                ESRI.ArcGIS.ADF.ComReleaser.ReleaseCOMObject(pQF);
                pQF = null;

                ESRI.ArcGIS.ADF.ComReleaser.ReleaseCOMObject(pFeaCur);
                pFeaCur = null;

                if (lstOid != null)
                {
                    lstOid.Clear();
                    lstOid.TrimExcess();
                    lstOid = null;
                }
            }
        }
    }
}
