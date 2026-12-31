using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace SidiBarrani.Training;

/// <summary>How good a network is at one moment of its training, against the stand-in for the search and by the house rules.</summary>
public sealed record Progress(double Minutes, double TensPerRound, double BidsMade, double SidisRight);

/// <summary>Draws the training as a page for the browser, anew with every moment, so that one can watch it learn.</summary>
public sealed class LearningCurve(string name)
{
    private const int Width = 720;
    private const int Height = 220;
    private const int Edge = 50;

    private readonly List<Progress> moments = [];

    public void Add(Progress progress, string file)
    {
        moments.Add(progress);
        File.WriteAllText(file, $$"""
            <!doctype html><html lang="en"><meta charset="utf-8"><title>{{name}}</title>
            <style>body { font: 15px system-ui; max-width: {{Width}}px; margin: 2em auto; color: #1d2320; background: #fbf7ec }
            svg { overflow: visible } text { font-size: 13px; fill: #5a635e } path { fill: none; stroke-width: 2.5 } line { stroke: #d8d2c0 }</style>
            <h1>{{name}}</h1>
            <h2>Tens written more per round than the search's stand-in</h2>
            {{Chart(-20, 20, ("", "#12382a", progress => progress.TensPerRound))}}
            <h2>Own bids that are made, own Sidis that are right, in percent</h2>
            {{Chart(0, 100, ("bids made", "#12382a", progress => progress.BidsMade), ("Sidis right", "#c8102e", progress => progress.SidisRight))}}
            </html>
            """);
    }

    private string Chart(int lowest, int highest, params (string Label, string Colour, Func<Progress, double> Value)[] lines)
    {
        double end = Math.Max(moments[^1].Minutes, 0.1);
        IEnumerable<string> grid = Enumerable.Range(0, 5).Select(step => lowest + ((highest - lowest) * step / 4)).Select(value =>
            $"""<line x1="{Edge}" x2="{Width}" y1="{Y(value)}" y2="{Y(value)}"/><text x="{Edge - 8}" y="{Y(value)}" text-anchor="end" dy="4">{value}</text>""");
        IEnumerable<string> curves = lines.Select(line =>
            $"""<path stroke="{line.Colour}" d="M{string.Join('L', moments.Select(moment => $"{X(moment.Minutes)} {Y(line.Value(moment))}"))}"/><text x="{Width + 6}" y="{Y(line.Value(moments[^1]))}" dy="4">{Text(line.Value(moments[^1]))} {line.Label}</text>""");

        return $"""<svg viewBox="0 0 {Width + 110} {Height + 30}" role="img">{string.Concat(grid)}{string.Concat(curves)}<text x="{Width}" y="{Height + 22}" text-anchor="end">{Text(end)} minutes</text></svg>""";

        string X(double minutes) => Text(Edge + ((Width - Edge) * minutes / end));

        string Y(double value) => Text(Height * (highest - Math.Clamp(value, lowest, highest)) / (highest - lowest));
    }

    private static string Text(double number) => number.ToString("0.#", CultureInfo.InvariantCulture);
}
