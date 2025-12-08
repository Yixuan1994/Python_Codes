using ESRI.ArcGIS.Geodatabase;
using ESRI.ArcGIS.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ConsoleApp2
{
    public class DeleteTableUtils
    {
        public const string LOG = "ITable执行";

        private int m_RollbackSize = 1000;

        public bool DeleteAllFea(IFeatureClass fc, string sSQLExpress)
        {
            ITable table = fc as ITable;
            table.DeleteSearchedRows(new QueryFilter() { WhereClause = sSQLExpress });
            return true;
        }

        public bool DeleteFea(IFeatureClass fc, string sQXDM)
        {
            string fcName = fc.AliasName;
            DateTime starTime = DateTime.Now;
            Console.WriteLine($"查询要删除的要素OID");
            List<int> oids = QueryOidsAndCount(fc, sQXDM);
            if (oids.Count < 1)
            {
                return false;
            }
            // 1. 临时禁用空间索引（10.2版本方式）
            Console.WriteLine($"禁用空间索引");
            bool originalAllowIndexing = false;
            ISpatialIndex spatialIndex = fc as ISpatialIndex;
            if (spatialIndex != null)
            {
                // 记录原始状态，后续恢复
                originalAllowIndexing = spatialIndex.AllowIndexing;
                // 设置为false：不允许更新空间索引（删除时跳过索引更新）
                spatialIndex.AllowIndexing = false;
                // 使现有索引无效（避免使用旧索引导致的潜在问题）
                spatialIndex.Invalidate();
            }
            // 2. 拆分OID集合为多个批次
            Console.WriteLine($"组织对应的OID，组织删除要素批次，每批{m_RollbackSize}条");
            List<List<int>> batchOidsList = new List<List<int>>();
            for (int i = 0; i < oids.Count; i += m_RollbackSize)
            {
                // 从当前索引i开始，截取不超过batchSize的元素
                int takeCount = Math.Min(m_RollbackSize, oids.Count - i); // 最后一批可能不足batchSize
                List<int> currentBatch = oids.GetRange(i, takeCount); // 截取子列表
                batchOidsList.Add(currentBatch);
            }

            ITable table = fc as ITable;
            string oidField = table.OIDFieldName;

            starTime = DateTime.Now;
            DateTime lastUpdate = DateTime.Now;
            int totalCount = batchOidsList.Sum(p => p.Count);
            foreach (List<int> batch in batchOidsList)
            {
                string whereClause = $"{oidField} IN ({string.Join(",", batch)})";
                table.DeleteSearchedRows(new QueryFilterClass() { WhereClause = whereClause });
            }
            if (spatialIndex != null)
            {
                spatialIndex.AllowIndexing = originalAllowIndexing; // 恢复原始设置
                spatialIndex.Invalidate(); // 触发索引重建（如果需要）
            }

            return true;
        }

        public List<int> QueryOidsAndCount(IFeatureClass fc, string QXDM)
        {
            List<int> oidList = new List<int>();
            if (fc == null) return oidList;
            // 将要素类转换为表接口（ITable）
            ITable table = fc as ITable;
            // 创建查询过滤器，只查询OID字段（效率关键）
            //IQueryFilter queryFilter = new QueryFilterClass() { SubFields = table.OIDFieldName, WhereClause = $"{qxdmFld} IS NULL OR {qxdmFld} = '' OR pch = '{sBatchID}'" };
            string sWhereClause = string.IsNullOrEmpty(QXDM) || QXDM.Equals("1=1") ? "1=1" : $"qxdm = '{QXDM}'";
            IQueryFilter queryFilter = new QueryFilterClass() { SubFields = table.OIDFieldName, WhereClause = sWhereClause };
            // 通过ITable查询，返回ICursor（纯属性游标）
            ICursor cursor = table.Search(queryFilter, false);
            try
            {
                IRow row;
                // 遍历行，获取OID（IRow.OID直接对应记录ID）
                while ((row = cursor.NextRow()) != null)
                {
                    oidList.Add(row.OID);
                }
            }
            catch
            { }
            finally
            {
                if (cursor != null)
                {
                    // 释放COM资源
                    ESRI.ArcGIS.ADF.ComReleaser.ReleaseCOMObject(cursor);
                }
            }

            return oidList;
        }

    }
}
