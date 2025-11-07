using ESRI.ArcGIS.Geodatabase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ConsoleApp2
{
    /// <summary>
    /// 按SQL删除
    /// </summary>
    public class DeleteBySQL
    {
        private IWorkspace m_Wks;
        public IWorkspace Wks { set => m_Wks = value; }

        private string m_FeaClsName;
        public string FeaClsName { set => m_FeaClsName = value; }

        private IFeatureClass m_FeaCls;
        public IFeatureClass FeaCls { set => m_FeaCls = value; }

        private string m_WhereClauseExpress;
        public string WhereClauseExpress { set => m_WhereClauseExpress = value; }

        public void Exucte()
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

                int iCount = 0;
                int iTotal = lstOid.Count;
                List<int> deleteOidList = new List<int>();
                string sDeleteSQL = $"DELETE FROM {m_FeaClsName}";
                string oidFld = m_FeaCls.OIDFieldName;
                foreach (int iOid in lstOid)
                {
                    deleteOidList.Add(iOid);
                    iCount++;
                    if (iCount % 1000 == 0)
                    {
                        Console.WriteLine($"当前已删除{iCount},共{iTotal}");
                        string sOidClause = string.Join(",", deleteOidList);
                        string sSQL = string.IsNullOrEmpty(sOidClause) ? $"{sDeleteSQL}" : $"{sDeleteSQL} WHERE {oidFld} IN ({sOidClause})";
                        m_Wks.ExecuteSQL(sSQL);
                        deleteOidList.Clear();
                    } 
                }

                if (deleteOidList.Count > 0)
                {
                    Console.WriteLine($"当前已删除{iCount},共{iTotal}");
                    string sOidClause = string.Join(",", deleteOidList);
                    string sSQL = string.IsNullOrEmpty(sOidClause) ? $"{sDeleteSQL}" : $"{sDeleteSQL} WHERE {oidFld} IN ({sOidClause})";
                    m_Wks.ExecuteSQL(sSQL);
                    deleteOidList.Clear();
                }
            }
            catch(Exception e)
            {
                ZtGeo.CommonUtils.LogWriter.WriteLog(ConstDef.LOG, e);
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
