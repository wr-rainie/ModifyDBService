using Ingr.SP3D.Common.Middle;
using Ingr.SP3D.Common.Middle.Services.Hidden;
using Ingr.SP3D.Common.Middle.Services;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ingr.SP3D.Common.Middle.Private;
using System.Data;

namespace SNEC_AutoCutHole_ServiceHandler.Services
{
    internal class DBService
    {
        SqlConnection sqlModConn;

        public string InitialDB()
        {
            string msg = "";

            try
            {
                bool bConnected = false;

                if (sqlModConn != null)
                {
                    try
                    {
                        if (sqlModConn.State != System.Data.ConnectionState.Open)
                        {
                            sqlModConn.Open();
                            bConnected = true;
                        }
                        else
                        {
                            bConnected = true;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }

                if (bConnected == false)
                {
                    //连接数据库
                    string serverName = MiddleServiceProvider.SiteMgr.ActiveSite.Server;
                    string dbName = MiddleServiceProvider.SiteMgr.ActiveSite.ActivePlant.PlantModel.Name;

                    SQLDBConnection conn = new SQLDBConnection(serverName, dbName);
                    sqlModConn = conn.Connection;
                }
            }
            catch (Exception)
            {
                msg = "连接数据库失败";
                return msg;
            }

            return msg;
        }

        internal List<string> FindAllPipelines()
        {
            var returnList = new List<string>();
            InitialDB();
            string sql = "select oid from JPipelineSystem";
            using (SqlCommand cmd = new SqlCommand(sql, sqlModConn))
            {
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    if (dt != null)
                    {
                        if (dt.Rows.Count > 0)
                        {
                            foreach (DataRow row in dt.Rows)
                            {
                                string oid = row[0].ToString();
                                returnList.Add(oid);
                            }
                        }
                    }
                }
            }

            return returnList;
        }

        internal List<string> FindAllSlab()
        {
            var returnList = new List<string>();
            InitialDB();
            string sql = "select oid from SPSSlabEntity";
            using (SqlCommand cmd = new SqlCommand(sql, sqlModConn))
            {
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    if (dt != null)
                    {
                        if (dt.Rows.Count > 0)
                        {
                            foreach (DataRow row in dt.Rows)
                            {
                                string oid = row[0].ToString();
                                returnList.Add(oid);
                            }
                        }
                    }
                }
            }

            return returnList;
        }

        internal List<string> FindAllWall()
        {
            var returnList = new List<string>();
            InitialDB();
            string sql = "select oid from STRUCTSPSWallPartV";
            using (SqlCommand cmd = new SqlCommand(sql, sqlModConn))
            {
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    if (dt != null)
                    {
                        if (dt.Rows.Count > 0)
                        {
                            foreach (DataRow row in dt.Rows)
                            {
                                string oid = row[0].ToString();
                                returnList.Add(oid);
                            }
                        }
                    }
                }
            }

            return returnList;
        }

        internal List<string> FindObjByRange(Position low, Position high, string objTableName)
        {
            var returnList = new List<string>();
            InitialDB();

            string sql = $@"select r.oid from JRange r join {objTableName} x on r.oid= x.oid where 
                (SELECT CASE WHEN r.xmin > {low.X} THEN r.xmin ELSE {low.X} END)<(SELECT CASE WHEN r.xmax < {high.X} THEN r.xmax ELSE {high.X} END)
                and (SELECT CASE WHEN r.ymin > {low.Y} THEN r.ymin ELSE {low.Y} END)<(SELECT CASE WHEN r.ymax < {high.Y} THEN r.ymax ELSE {high.Y} END)
                and (SELECT CASE WHEN r.zmin > {low.Z} THEN r.zmin ELSE {low.Z} END)<(SELECT CASE WHEN r.zmax < {high.Z} THEN r.zmax ELSE {high.Z} END)";
            using (SqlCommand cmd = new SqlCommand(sql, sqlModConn))
            {
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    if (dt != null)
                    {
                        if (dt.Rows.Count > 0)
                        {
                            foreach (DataRow row in dt.Rows)
                            {
                                string oid = row[0].ToString();
                                returnList.Add(oid);
                            }
                        }
                    }
                }
            }

            return returnList;
        }

    }
}
