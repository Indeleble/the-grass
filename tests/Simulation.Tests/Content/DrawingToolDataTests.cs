using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The parameters of the snap and of the guides, written as data (herramientas-de-trazado 042).</summary>
public sealed class DrawingToolDataTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-drawing-tool-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-H042-1, CA-H042-3
    [Fact]
    public void BaseData_DrawingTool_HasTheValuesOfTheSpecification()
    {
        var drawing = BaseGameContent.DrawingTool(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(
            new DrawingToolParameters(
                SnapDistancePx: 12,
                MaxSnapDistanceM: 5,
                MaxLayoutMPerPx: 1,
                MinSelectionRadiusPx: 8,
                AngleStepDeg: 15,
                GuideDistanceStepM: 1,
                AutoAngleSnapDeg: 4,
                GuideVisibleLengthM: 40,
                AutoPerpendicularEnabled: true,
                HeightStepM: 0.25,
                MinStrokeWidthM: 2,
                MaxStrokeWidthM: 20,
                StrokeWidthStepM: 2,
                DefaultTrenchWidthM: 2,
                DefaultTrenchDepthM: 1,
                MaxTrenchDepthM: 5,
                MinAreaM2: 4,
                MinTerrainPointSpacingM: 2,
                DefaultWallMaterial: "stone",
                DefaultFootbridgeEndHeightM: 0.5,
                DitchSlopeStepMPerM: 0.001,
                DitchWidthStepM: 0.1,
                DitchDepthStepM: 0.1,
                DitchIntakeStepM: 0.05,
                MaxDitchSlopeMPerM: 0.05,
                // The values of these blocks are those of PlanViewDataTests and CursorViewDataTests.
                PlanView: drawing.PlanView,
                MagnetView: drawing.MagnetView,
                TrenchView: drawing.TrenchView),
            drawing);
    }

    // CA-H042-3: presentation data, like the camera's.
    [Fact]
    public void BaseData_DrawingTool_StaysOutOfTheHashOfTheContent()
    {
        var loaded = BaseGameContent.LoadWithPresentation(DataFolderTests.Find());

        Assert.DoesNotContain(DrawingToolBinding.Name, loaded.Content.Tables.Keys);
        Assert.Contains(DrawingToolBinding.Name, loaded.Presentation.Tables.Keys);
    }

    // CA-H042-2: the ranges of the specification, at both ends.
    [Theory]
    [InlineData("snap_distance_px", "3")]
    [InlineData("snap_distance_px", "41")]
    [InlineData("max_snap_distance_m", "1.9")]
    [InlineData("max_snap_distance_m", "20.1")]
    [InlineData("max_layout_m_per_px", "0.1")]
    [InlineData("max_layout_m_per_px", "5.1")]
    [InlineData("angle_step_deg", "0.9")]
    [InlineData("angle_step_deg", "46")]
    [InlineData("guide_distance_step_m", "0.09")]
    [InlineData("guide_distance_step_m", "10.1")]
    [InlineData("auto_angle_snap_deg", "-1")]
    [InlineData("auto_angle_snap_deg", "11")]
    [InlineData("guide_visible_length_m", "9")]
    [InlineData("guide_visible_length_m", "101")]
    // CA-H139-3: radio_seleccion_min_px of camera and controls, from 4 to 20.
    [InlineData("min_selection_radius_px", "3")]
    [InlineData("min_selection_radius_px", "21")]
    // Story 110b: no higher than the lowest maximum a pillar may have.
    [InlineData("default_footbridge_end_height_m", "-0.1")]
    [InlineData("default_footbridge_end_height_m", "3.1")]
    // CA-H015a-1: the steps of the buttons of the ditch; 0 would leave a button that changes nothing.
    [InlineData("ditch_slope_step_m_m", "0")]
    [InlineData("ditch_slope_step_m_m", "0.00009")]
    [InlineData("ditch_slope_step_m_m", "0.0101")]
    [InlineData("ditch_width_step_m", "0")]
    [InlineData("ditch_width_step_m", "0.21")]
    [InlineData("ditch_depth_step_m", "0")]
    [InlineData("ditch_depth_step_m", "0.21")]
    [InlineData("ditch_intake_step_m", "0")]
    [InlineData("ditch_intake_step_m", "0.21")]
    // CA-H015b-2: the highest slope the ditch tool lets the player choose.
    [InlineData("max_ditch_slope_m_m", "-0.001")]
    [InlineData("max_ditch_slope_m_m", "0.0501")]
    public void Load_ValueOutOfItsRange_IsRejectedNamingIt(string name, string value)
    {
        Write(overridden: (name, value));

        var error = Assert.Single(Assert.Throws<ContentLoadException>(Load).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }

    // CA-H042-2: the ends themselves load; 0 turns the automatic angle snap off.
    [Theory]
    [InlineData("snap_distance_px", "4")]
    [InlineData("snap_distance_px", "40")]
    [InlineData("max_snap_distance_m", "2")]
    [InlineData("max_snap_distance_m", "20")]
    [InlineData("max_layout_m_per_px", "0.2")]
    [InlineData("max_layout_m_per_px", "5")]
    [InlineData("angle_step_deg", "1")]
    [InlineData("angle_step_deg", "45")]
    [InlineData("guide_distance_step_m", "0.1")]
    [InlineData("guide_distance_step_m", "10")]
    [InlineData("auto_angle_snap_deg", "0")]
    [InlineData("auto_angle_snap_deg", "10")]
    [InlineData("guide_visible_length_m", "10")]
    [InlineData("guide_visible_length_m", "100")]
    [InlineData("min_selection_radius_px", "4")]
    [InlineData("min_selection_radius_px", "20")]
    [InlineData("default_footbridge_end_height_m", "0")]
    [InlineData("default_footbridge_end_height_m", "3")]
    [InlineData("ditch_slope_step_m_m", "0.0001")]
    [InlineData("ditch_slope_step_m_m", "0.01")]
    [InlineData("ditch_width_step_m", "0.01")]
    [InlineData("ditch_width_step_m", "0.2")]
    [InlineData("ditch_depth_step_m", "0.01")]
    [InlineData("ditch_depth_step_m", "0.2")]
    [InlineData("ditch_intake_step_m", "0.01")]
    [InlineData("ditch_intake_step_m", "0.2")]
    [InlineData("max_ditch_slope_m_m", "0")]
    [InlineData("max_ditch_slope_m_m", "0.05")]
    public void Load_ValueAtTheEndOfItsRange_Loads(string name, string value)
    {
        Write(overridden: (name, value));

        var loaded = Load();

        Assert.Contains(DrawingToolBinding.Name, loaded.Presentation.Tables.Keys);
    }

    // CA-H042-2
    [Theory]
    [InlineData("auto_perpendicular_enabled")]
    [InlineData("snap_distance_px")]
    [InlineData("guide_visible_length_m")]
    [InlineData("min_selection_radius_px")]
    [InlineData("default_footbridge_end_height_m")]
    [InlineData("ditch_slope_step_m_m")]
    [InlineData("ditch_width_step_m")]
    [InlineData("ditch_depth_step_m")]
    [InlineData("ditch_intake_step_m")]
    [InlineData("max_ditch_slope_m_m")]
    public void Load_ValueThatIsMissing_IsRejectedNamingIt(string name)
    {
        Write(missing: name);

        var error = Assert.Single(Assert.Throws<ContentLoadException>(Load).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }

    // CA-H042-2: the snap may not reach less far than two nodes may stand apart.
    [Fact]
    public void Load_MaxSnapDistanceBelowTheMinNodeSpacing_IsRejectedNamingBoth()
    {
        Write(overridden: ("max_snap_distance_m", "5"), minNodeSpacingM: "6");

        var error = Assert.Single(Assert.Throws<ContentLoadException>(Load).Errors);

        Assert.Contains("max_snap_distance_m", error.Key + error.Reason, StringComparison.Ordinal);
        Assert.Contains("min_node_spacing_m", error.Reason, StringComparison.Ordinal);
    }

    // CA-H042-2: equal is enough (≥ in the specification).
    [Fact]
    public void Load_MaxSnapDistanceEqualToTheMinNodeSpacing_Loads()
    {
        Write(overridden: ("max_snap_distance_m", "6"), minNodeSpacingM: "6");

        var loaded = Load();

        Assert.Contains(DrawingToolBinding.Name, loaded.Presentation.Tables.Keys);
    }

    // CA-H042-3: a value changed in the data is what the presentation reads.
    [Fact]
    public void Load_ValueChangedInData_IsWhatTheParametersCarry()
    {
        Write(overridden: ("snap_distance_px", "20"));

        var loaded = Load();

        var table = (TheGrass.Simulation.Content.IContentTable<DrawingToolParameters>)
            loaded.Presentation.Tables[DrawingToolBinding.Name];
        Assert.Equal(20, table.Get(table.IdOf(DrawingToolBinding.EntryId)).SnapDistancePx);
    }

    // CA-H139-1
    [Fact]
    public void Load_SelectionRadiusChangedInData_IsWhatTheParametersCarry()
    {
        Write(overridden: ("min_selection_radius_px", "15"));

        Assert.Equal(15, BaseGameContent.DrawingTool(Load()).MinSelectionRadiusPx);
    }

    // CA-H015a-2: the ditch is measured in whole centimetres, and so are the steps that move it.
    [Theory]
    [InlineData("ditch_width_step_m", "0.015")]
    [InlineData("ditch_depth_step_m", "0.015")]
    [InlineData("ditch_intake_step_m", "0.015")]
    public void Load_StepThatIsNotWholeCentimetres_IsRejectedNamingIt(string name, string value)
    {
        Write(overridden: (name, value));

        var error = Assert.Single(Assert.Throws<ContentLoadException>(Load).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }

    // CA-H015a-3: the steps come from the data, not from the code.
    [Fact]
    public void Load_DitchStepsChangedInData_AreWhatTheParametersCarry()
    {
        Write(
            ("ditch_slope_step_m_m", "0.002"),
            ("ditch_width_step_m", "0.02"),
            ("ditch_depth_step_m", "0.03"),
            ("ditch_intake_step_m", "0.04"));

        var drawing = BaseGameContent.DrawingTool(Load());

        Assert.Equal(
            (0.002, 0.02, 0.03, 0.04),
            (drawing.DitchSlopeStepMPerM, drawing.DitchWidthStepM, drawing.DitchDepthStepM, drawing.DitchIntakeStepM));
    }

    // CA-H015b-3: the ceiling of the slope comes from the data, not from the code.
    [Fact]
    public void Load_MaxDitchSlopeChangedInData_IsWhatTheParametersCarry()
    {
        Write(overridden: ("max_ditch_slope_m_m", "0.03"));

        Assert.Equal(0.03, BaseGameContent.DrawingTool(Load()).MaxDitchSlopeMPerM);
    }

    private LoadedContent Load() => BaseGameContent.LoadWithPresentation(_folder.FullName);

    // The whole base data, with the file of the drawing tool and the limits of the roads written by the test.
    private void Write((string Name, string Value)? overridden = null, string? missing = null, string minNodeSpacingM = "2") =>
        Write(overridden is { } one ? [one] : [], missing, minNodeSpacingM);

    private void Write(params (string Name, string Value)[] overridden) => Write(overridden, null, "2");

    private void Write((string Name, string Value)[] overridden, string? missing, string minNodeSpacingM)
    {
        string Field(string name, string value)
        {
            var changed = Array.Find(overridden, set => set.Name == name).Value;
            return name == missing ? string.Empty : $"\"{name}\": {changed ?? value},";
        }

        DataCopy.Of(DataFolderTests.Find(), _folder.FullName);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var entry = JsonNode.Parse(
            File.ReadAllText(Path.Combine(_folder.FullName, DrawingToolBinding.DataPath)), null, options)!["drawing"]![0]!;
        string Block(string name) => entry[name]!.ToJsonString();
        File.WriteAllText(
            Path.Combine(_folder.FullName, RoadLimitsBinding.DataPath),
            $$"""
            {
              "$schema": "limits.schema.json",
              "schema_version": 1,
              "max_walkable_slope_deg": 30,
              "min_node_spacing_m": {{minNodeSpacingM}}
            }
            """);
        File.WriteAllText(
            Path.Combine(_folder.FullName, DrawingToolBinding.DataPath),
            $$"""
            {
              "$schema": "drawing.schema.json",
              "schema_version": 1,
              "drawing": [
                {
                  {{Field("snap_distance_px", "12")}}
                  {{Field("max_snap_distance_m", "5")}}
                  {{Field("max_layout_m_per_px", "1")}}
                  {{Field("min_selection_radius_px", "8")}}
                  {{Field("angle_step_deg", "15")}}
                  {{Field("guide_distance_step_m", "1")}}
                  {{Field("auto_angle_snap_deg", "4")}}
                  {{Field("guide_visible_length_m", "40")}}
                  {{Field("auto_perpendicular_enabled", "true")}}
                  {{Field("height_step_m", "0.25")}}
                  {{Field("min_stroke_width_m", "2")}}
                  {{Field("max_stroke_width_m", "20")}}
                  {{Field("stroke_width_step_m", "2")}}
                  {{Field("default_trench_width_m", "2")}}
                  {{Field("default_trench_depth_m", "1")}}
                  {{Field("max_trench_depth_m", "5")}}
                  {{Field("min_area_m2", "4")}}
                  {{Field("min_terrain_point_spacing_m", "2")}}
                  {{Field("default_wall_material", "\"stone\"")}}
                  {{Field("default_footbridge_end_height_m", "0.5")}}
                  {{Field("ditch_slope_step_m_m", "0.001")}}
                  {{Field("ditch_width_step_m", "0.1")}}
                  {{Field("ditch_depth_step_m", "0.1")}}
                  {{Field("ditch_intake_step_m", "0.05")}}
                  {{Field("max_ditch_slope_m_m", "0.05")}}
                  "plan_view": {{Block("plan_view")}},
                  "magnet_view": {{Block("magnet_view")}},
                  "trench_view": {{Block("trench_view")}},
                  "id": "default"
                }
              ]
            }
            """);
    }
}
