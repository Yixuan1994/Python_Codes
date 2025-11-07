# -*- coding: utf-8 -*-
"""
调试版本 - 用于诊断参数传递问题
"""
import arcpy
import sys
import os

arcpy.env.overwriteOutput = True

def debug_parameters():
    """调试参数获取"""
    arcpy.AddMessage("=" * 60)
    arcpy.AddMessage("DEBUG: Parameter Information")
    arcpy.AddMessage("=" * 60)
    
    # 显示Python和系统信息
    arcpy.AddMessage("Python version: %s" % sys.version)
    arcpy.AddMessage("Script path: %s" % sys.argv[0] if sys.argv else "Unknown")
    arcpy.AddMessage("Working directory: %s" % os.getcwd())
    
    # 显示命令行参数
    arcpy.AddMessage("\nCommand line arguments (%d):" % len(sys.argv))
    for i, arg in enumerate(sys.argv):
        arcpy.AddMessage("  sys.argv[%d]: %s" % (i, arg))
    
    # 尝试获取ArcGIS参数
    arcpy.AddMessage("\nArcGIS Parameters:")
    for i in range(10):  # 尝试获取前10个参数
        try:
            param = arcpy.GetParameterAsText(i)
            if param:
                arcpy.AddMessage("  Parameter %d: %s" % (i, param))
                # 检查参数类型
                try:
                    param_obj = arcpy.GetParameter(i)
                    if param_obj:
                        arcpy.AddMessage("    Type: %s" % type(param_obj))
                except:
                    pass
        except:
            break
    
    # 显示环境变量
    arcpy.AddMessage("\nRelevant Environment Variables:")
    for key in os.environ:
        if 'GP' in key or 'PARAM' in key:
            arcpy.AddMessage("  %s = %s" % (key, os.environ[key]))
    
    arcpy.AddMessage("=" * 60)

def get_parameter_safe(index, param_name=""):
    """安全获取参数"""
    value = None
    
    # 方法1: GetParameterAsText
    try:
        value = arcpy.GetParameterAsText(index)
        if value and value.strip():
            arcpy.AddMessage("Got %s from GetParameterAsText: %s" % (param_name, value))
            return value
    except Exception as e:
        arcpy.AddMessage("GetParameterAsText error: %s" % str(e))
    
    # 方法2: sys.argv
    try:
        if len(sys.argv) > index + 1:
            value = sys.argv[index + 1]
            if value and value.strip():
                arcpy.AddMessage("Got %s from sys.argv: %s" % (param_name, value))
                return value
    except Exception as e:
        arcpy.AddMessage("sys.argv error: %s" % str(e))
    
    return value

def validate_and_fix_path(fc_path):
    """验证并修复要素类路径"""
    if not fc_path:
        return None
    
    arcpy.AddMessage("Original path: %s" % fc_path)
    
    # 处理路径分隔符
    fc_path = fc_path.replace("/", "\\")
    
    # 检查是否存在
    if arcpy.Exists(fc_path):
        arcpy.AddMessage("Path exists as-is: %s" % fc_path)
        return fc_path
    
    # 尝试不同的编码
    try:
        # 如果路径包含中文，尝试不同的处理方式
        if any(ord(c) > 127 for c in fc_path):
            arcpy.AddMessage("Path contains non-ASCII characters")
            # 尝试原样使用
            if arcpy.Exists(fc_path):
                return fc_path
    except:
        pass
    
    arcpy.AddMessage("Path does not exist: %s" % fc_path)
    return fc_path

def process_where_clause(where_sql):
    """处理WHERE条件"""
    if not where_sql:
        return None
    
    arcpy.AddMessage("Original WHERE: %s" % where_sql)
    
    # 检查引号问题
    if "'" in where_sql:
        arcpy.AddMessage("WHERE contains single quotes")
    if '"' in where_sql:
        arcpy.AddMessage("WHERE contains double quotes")
    
    # 不做任何修改，原样返回
    return where_sql

def main():
    """主函数"""
    try:
        arcpy.AddMessage("=" * 60)
        arcpy.AddMessage("Delete Features Tool - Debug Version")
        arcpy.AddMessage("=" * 60)
        
        # 调试参数
        debug_parameters()
        
        # 获取参数
        input_fc = get_parameter_safe(0, "input_fc")
        where_sql = get_parameter_safe(1, "where_sql")
        
        # 验证参数
        if not input_fc:
            arcpy.AddError("ERROR: No input feature class")
            arcpy.AddMessage("\nPossible reasons:")
            arcpy.AddMessage("1. Parameter not passed correctly from ArcEngine")
            arcpy.AddMessage("2. Parameter index mismatch")
            arcpy.AddMessage("3. Encoding issue with path")
            sys.exit(1)
        
        # 处理路径
        input_fc = validate_and_fix_path(input_fc)
        
        # 处理WHERE条件
        where_sql = process_where_clause(where_sql)
        
        if not where_sql:
            arcpy.AddError("ERROR: No WHERE clause")
            sys.exit(1)
        
        # 尝试执行删除
        arcpy.AddMessage("\n" + "=" * 60)
        arcpy.AddMessage("Attempting to delete features...")
        arcpy.AddMessage("Feature Class: %s" % input_fc)
        arcpy.AddMessage("WHERE Clause: %s" % where_sql)
        
        # 检查要素类是否存在
        if not arcpy.Exists(input_fc):
            arcpy.AddError("Feature class does not exist!")
            arcpy.AddMessage("Checked path: %s" % input_fc)
            
            # 尝试列出工作空间内容
            try:
                workspace = os.path.dirname(input_fc)
                if arcpy.Exists(workspace):
                    arcpy.AddMessage("\nWorkspace exists: %s" % workspace)
                    arcpy.env.workspace = workspace
                    fcs = arcpy.ListFeatureClasses()
                    if fcs:
                        arcpy.AddMessage("Available feature classes:")
                        for fc in fcs:
                            arcpy.AddMessage("  - %s" % fc)
            except:
                pass
            
            sys.exit(1)
        
        # 获取要素类信息
        try:
            desc = arcpy.Describe(input_fc)
            arcpy.AddMessage("\nFeature Class Info:")
            arcpy.AddMessage("  Type: %s" % desc.dataType)
            arcpy.AddMessage("  Path: %s" % desc.catalogPath)
            arcpy.AddMessage("  Shape Type: %s" % desc.shapeType if hasattr(desc, 'shapeType') else "N/A")
        except Exception as e:
            arcpy.AddError("Cannot describe feature class: %s" % str(e))
        
        # 统计要删除的要素
        arcpy.AddMessage("\nCounting features...")
        temp_layer = "temp_layer_%d" % os.getpid()
        
        try:
            # 创建要素图层
            arcpy.MakeFeatureLayer_management(input_fc, temp_layer, where_sql)
            result = arcpy.GetCount_management(temp_layer)
            count = int(result[0])
            
            if count == 0:
                arcpy.AddMessage("No features match the WHERE clause")
                sys.exit(0)
            
            arcpy.AddMessage("Found %d features to delete" % count)
            
            # 删除要素
            arcpy.AddMessage("Deleting features...")
            
            # 使用UpdateCursor删除
            deleted = 0
            with arcpy.da.UpdateCursor(input_fc, ["OID@"], where_sql) as cursor:
                for row in cursor:
                    cursor.deleteRow()
                    deleted += 1
                    if deleted % 100 == 0:
                        arcpy.AddMessage("  Deleted %d features..." % deleted)
            
            arcpy.AddMessage("Successfully deleted %d features" % deleted)
            
            # 设置输出参数
            try:
                arcpy.SetParameter(2, deleted)
            except:
                pass
            
        except Exception as e:
            arcpy.AddError("Error during deletion: %s" % str(e))
            import traceback
            arcpy.AddError(traceback.format_exc())
            sys.exit(1)
        
        finally:
            # 清理
            if arcpy.Exists(temp_layer):
                arcpy.Delete_management(temp_layer)
        
        arcpy.AddMessage("\nTool completed successfully!")
        sys.exit(0)
        
    except SystemExit:
        raise
    except Exception as e:
        arcpy.AddError("Unexpected error: %s" % str(e))
        import traceback
        arcpy.AddError(traceback.format_exc())
        sys.exit(1)

if __name__ == "__main__":
    main()


