// GeoFence — the C# mimic of GeoFenceAI, the geographical
// advertisement engine (Leg 1, Node.js).
//
// Same architecture as the original: the pure shape math from
// shapes.js (circle, square and triangle fences, with the
// equirectangular approximation for small fences) and the
// create/check rules from server.js (validation, the merchant's
// fences, matches sorted by distance). Only the language changed.
//
// Notes on fidelity:
// - All distances are in meters, all angles in doubles, the way
//   the JavaScript is. .NET has no Math.Hypot, so the distance
//   uses sqrt(dx^2 + dy^2) directly, which is what Math.hypot
//   computes for values of this size.
// - The server talks to Postgres and PostGIS in the original.
//   Here the store is in memory, so the same create and check
//   rules run without a database — the validation messages, the
//   centroid rule for triangles, and the distance ordering are
//   all exactly as the server does them.
// - Matches sort by distance with a stable sort, the way the
//   JavaScript sort does: two fences at the same distance stay
//   in the order they were created.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GeoFenceApp
{
    // A latitude/longitude point.
    struct Point
    {
        public double Lat;
        public double Lng;
    }

    // ------------------------------------------------------------
    // SHAPE MATH (shapes.js)
    // ------------------------------------------------------------

    static class Shapes
    {
        public const double MetersPerDegreeLat = 111320;

        public static (double Dx, double Dy) ToMeters(
            double lat, double lng, double centerLat, double centerLng)
        {
            double dy = (lat - centerLat) * MetersPerDegreeLat;
            double dx = (lng - centerLng) * MetersPerDegreeLat
                * Math.Cos((centerLat * Math.PI) / 180);
            return (dx, dy);
        }

        public static double DistanceMeters(
            double lat, double lng, double centerLat, double centerLng)
        {
            var (dx, dy) = ToMeters(lat, lng, centerLat, centerLng);
            // .NET has no Math.Hypot, so this is the straight
            // sqrt(dx^2 + dy^2) the JavaScript Math.hypot computes
            // for values of this size.
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // Circle: inside when the point is within radius_meters of
        // the center.
        public static bool InsideCircle(double lat, double lng, Fence fence)
        {
            return DistanceMeters(lat, lng, fence.Lat, fence.Lng)
                <= fence.RadiusMeters!.Value;
        }

        // Square: radius_meters is the HALF-SIDE, so the square is
        // 2 * radius meters wide. Inside when the point is within
        // radius_meters on both axes.
        public static bool InsideSquare(double lat, double lng, Fence fence)
        {
            var (dx, dy) = ToMeters(lat, lng, fence.Lat, fence.Lng);
            return Math.Abs(dx) <= fence.RadiusMeters!.Value
                && Math.Abs(dy) <= fence.RadiusMeters!.Value;
        }

        // Triangle: fence.Vertices holds three { lat, lng } points.
        // Inside when the point is on the same side of all three
        // edges.
        private static double Sign(
            double ax, double ay, double bx, double by, double cx, double cy)
        {
            return (ax - cx) * (by - cy) - (bx - cx) * (ay - cy);
        }

        public static bool InsideTriangle(double lat, double lng, Fence fence)
        {
            var vertices = fence.Vertices!;
            var a = vertices[0];
            var b = vertices[1];
            var c = vertices[2];
            double centroidLat = (a.Lat + b.Lat + c.Lat) / 3;
            double centroidLng = (a.Lng + b.Lng + c.Lng) / 3;
            var p = ToMeters(lat, lng, centroidLat, centroidLng);
            var pa = ToMeters(a.Lat, a.Lng, centroidLat, centroidLng);
            var pb = ToMeters(b.Lat, b.Lng, centroidLat, centroidLng);
            var pc = ToMeters(c.Lat, c.Lng, centroidLat, centroidLng);
            double d1 = Sign(p.Dx, p.Dy, pa.Dx, pa.Dy, pb.Dx, pb.Dy);
            double d2 = Sign(p.Dx, p.Dy, pb.Dx, pb.Dy, pc.Dx, pc.Dy);
            double d3 = Sign(p.Dx, p.Dy, pc.Dx, pc.Dy, pa.Dx, pa.Dy);
            bool hasNeg = d1 < 0 || d2 < 0 || d3 < 0;
            bool hasPos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(hasNeg && hasPos);
        }

        // Distance used to order matches: distance to the fence
        // center (or to the triangle's centroid).
        public static double FenceDistance(double lat, double lng, Fence fence)
        {
            if (fence.Shape == "triangle")
            {
                var vertices = fence.Vertices!;
                return DistanceMeters(lat, lng,
                    (vertices[0].Lat + vertices[1].Lat + vertices[2].Lat) / 3,
                    (vertices[0].Lng + vertices[1].Lng + vertices[2].Lng) / 3);
            }
            return DistanceMeters(lat, lng, fence.Lat, fence.Lng);
        }

        public static (bool Inside, double? DistanceMeters) CheckFence(
            double lat, double lng, Fence fence)
        {
            bool inside = fence.Shape switch
            {
                "circle" => InsideCircle(lat, lng, fence),
                "square" => InsideSquare(lat, lng, fence),
                "triangle" => InsideTriangle(lat, lng, fence),
                _ => false,
            };
            if (fence.Shape != "circle" && fence.Shape != "square" && fence.Shape != "triangle")
                return (false, null);
            return (inside, FenceDistance(lat, lng, fence));
        }

        // The stored center of a triangle fence is its centroid.
        public static Point TriangleCentroid(List<Point> vertices)
        {
            return new Point
            {
                Lat = (vertices[0].Lat + vertices[1].Lat + vertices[2].Lat) / 3,
                Lng = (vertices[0].Lng + vertices[1].Lng + vertices[2].Lng) / 3,
            };
        }
    }

    // ------------------------------------------------------------
    // FENCES AND THE STORE (server.js, in memory)
    // ------------------------------------------------------------

    class Fence
    {
        public int Id;
        public string MerchantId = "";
        public string? Name;
        public string Shape = "circle";
        public double? RadiusMeters;
        public List<Point>? Vertices;
        public double Lat;
        public double Lng;
        // Filled in by a check.
        public bool Inside;
        public double DistanceMeters;
    }

    class CreateResult
    {
        public Fence? Fence;
        public string? Error;
    }

    class CheckResult
    {
        public bool Inside;
        public List<Fence> Fences = new List<Fence>();
        public string? Error;
    }

    class GeoFenceService
    {
        private readonly List<Fence> _store = new List<Fence>();
        private int _nextId = 1;

        private static readonly string[] ShapesList =
            { "circle", "square", "triangle" };

        private static bool IsNumber(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private static bool ValidLat(double lat) =>
            IsNumber(lat) && lat >= -90 && lat <= 90;

        private static bool ValidLng(double lng) =>
            IsNumber(lng) && lng >= -180 && lng <= 180;

        private static bool ValidPoint(Point point) =>
            ValidLat(point.Lat) && ValidLng(point.Lng);

        // Create a geofence, the way POST /geofences does.
        public CreateResult CreateFence(
            string merchantId, string? name, string shape,
            double lat, double lng, double radiusMeters,
            List<Point>? vertices)
        {
            if (string.IsNullOrEmpty(merchantId))
                return new CreateResult { Error = "merchant_id is required" };
            if (!ShapesList.Contains(shape))
                return new CreateResult { Error = "shape must be 'circle', 'square' or 'triangle'" };

            double centerLat = lat;
            double centerLng = lng;
            double? storedRadius = radiusMeters;
            List<Point>? storedVertices = null;

            if (shape == "triangle")
            {
                if (vertices == null || vertices.Count != 3
                    || !vertices.All(ValidPoint))
                    return new CreateResult { Error = "triangle needs vertices: three { lat, lng } points" };
                var centroid = Shapes.TriangleCentroid(vertices);
                centerLat = centroid.Lat;
                centerLng = centroid.Lng;
                storedRadius = null;
                storedVertices = vertices;
            }
            else
            {
                if (!ValidLat(lat) || !ValidLng(lng))
                    return new CreateResult { Error = "lat and lng are required and must be valid coordinates" };
                if (!IsNumber(radiusMeters) || radiusMeters <= 0)
                    return new CreateResult { Error = "radius_meters is required and must be greater than 0" };
            }

            var fence = new Fence
            {
                Id = _nextId++,
                MerchantId = merchantId,
                Name = name,
                Shape = shape,
                RadiusMeters = storedRadius,
                Vertices = storedVertices,
                Lat = centerLat,
                Lng = centerLng,
            };
            _store.Add(fence);
            return new CreateResult { Fence = fence };
        }

        // Check if a point is inside any of a merchant's geofences,
        // the way GET /check does.
        public CheckResult Check(double lat, double lng, string merchantId)
        {
            if (!ValidLat(lat) || !ValidLng(lng))
                return new CheckResult { Error = "lat and lng query parameters are required and must be valid coordinates" };
            if (string.IsNullOrEmpty(merchantId))
                return new CheckResult { Error = "merchant_id query parameter is required" };

            var fences = _store
                .Where(f => f.MerchantId == merchantId)
                .Select(f =>
                {
                    var (inside, distance) = Shapes.CheckFence(lat, lng, f);
                    f.Inside = inside;
                    f.DistanceMeters = distance!.Value;
                    return f;
                })
                .Where(f => f.Inside)
                .OrderBy(f => f.DistanceMeters)
                .ToList();

            return new CheckResult { Inside = fences.Count > 0, Fences = fences };
        }
    }

    // ------------------------------------------------------------
    // DEMO
    // ------------------------------------------------------------

    class Program
    {
        // A street corner in New York. 1 degree of latitude is
        // ~111,320 m here, 1 degree of longitude ~84,400 m
        // (cos 40.7 degrees is about 0.758).
        private const double Lat = 40.7128;
        private const double Lng = -74.006;

        private static Point North(double meters) =>
            new Point { Lat = Lat + meters / 111320, Lng = Lng };

        private static Point East(double meters) =>
            new Point { Lat = Lat, Lng = Lng + meters / (111320 * 0.758) };

        private static string Bool(bool b) => b ? "true" : "false";

        private static string F6(double x) =>
            x.ToString("F6", CultureInfo.InvariantCulture);

        static int Main()
        {
            Console.Write("GeoFenceAI — geographical advertisement engine\n");

            var circle = new Fence
            {
                Shape = "circle", Lat = Lat, Lng = Lng, RadiusMeters = 100,
            };
            var square = new Fence
            {
                Shape = "square", Lat = Lat, Lng = Lng, RadiusMeters = 100,
            };
            var triangle = new Fence
            {
                Shape = "triangle",
                Vertices = new List<Point>
                {
                    new Point { Lat = Lat, Lng = Lng },
                    new Point { Lat = Lat + 0.001, Lng = Lng },
                    new Point { Lat = Lat, Lng = Lng + 0.001 },
                },
            };
            var centroid = new Point
            {
                Lat = Lat + 0.001 / 3,
                Lng = Lng + 0.001 / 3,
            };
            var corner = new Point
            {
                Lat = North(90).Lat,
                Lng = East(90).Lng,
            };

            var n50 = North(50);
            var n150 = North(150);
            var n500 = North(500);
            var e110 = East(110);

            Console.Write("circle 50m north: inside "
                + Bool(Shapes.InsideCircle(n50.Lat, n50.Lng, circle)) + "\n");
            Console.Write("circle 150m north: inside "
                + Bool(Shapes.InsideCircle(n150.Lat, n150.Lng, circle)) + "\n");
            Console.Write("square corner 90m: inside "
                + Bool(Shapes.InsideSquare(corner.Lat, corner.Lng, square)) + "\n");
            Console.Write("square 110m east: inside "
                + Bool(Shapes.InsideSquare(e110.Lat, e110.Lng, square)) + "\n");
            Console.Write("triangle centroid: inside "
                + Bool(Shapes.InsideTriangle(centroid.Lat, centroid.Lng, triangle)) + "\n");
            Console.Write("triangle 500m north: inside "
                + Bool(Shapes.InsideTriangle(n500.Lat, n500.Lng, triangle)) + "\n");
            var cf = Shapes.CheckFence(n50.Lat, n50.Lng, circle);
            Console.Write("checkFence 50m north: inside " + Bool(cf.Inside)
                + ", distance_meters " + F6(cf.DistanceMeters!.Value) + "\n");

            var service = new GeoFenceService();

            var c1 = service.CreateFence("shop-1", "Downtown Circle",
                "circle", Lat, Lng, 100, null);
            Console.Write("create circle: " + (c1.Error != null
                ? "error " + c1.Error
                : "id " + c1.Fence!.Id + " " + c1.Fence.Shape + " " + c1.Fence.Name) + "\n");
            var c2 = service.CreateFence("shop-1", "Downtown Square",
                "square", Lat, Lng, 100, null);
            Console.Write("create square: " + (c2.Error != null
                ? "error " + c2.Error
                : "id " + c2.Fence!.Id + " " + c2.Fence.Shape + " " + c2.Fence.Name) + "\n");
            var c3 = service.CreateFence("shop-1", "Downtown Triangle",
                "triangle", 0, 0, 0, triangle.Vertices);
            Console.Write("create triangle: " + (c3.Error != null
                ? "error " + c3.Error
                : "id " + c3.Fence!.Id + " " + c3.Fence.Shape + " " + c3.Fence.Name) + "\n");
            var bad1 = service.CreateFence("", "No Merchant",
                "circle", Lat, Lng, 100, null);
            Console.Write("create without merchant_id: error " + bad1.Error + "\n");
            var bad2 = service.CreateFence("shop-1", "Bad Shape",
                "hexagon", Lat, Lng, 100, null);
            Console.Write("create bad shape: error " + bad2.Error + "\n");
            var bad3 = service.CreateFence("shop-1", "Bad Triangle",
                "triangle", 0, 0, 0,
                new List<Point> { new Point { Lat = Lat, Lng = Lng } });
            Console.Write("create bad triangle: error " + bad3.Error + "\n");

            var near = service.Check(n50.Lat, n50.Lng, "shop-1");
            Console.Write("check 50m north: inside " + Bool(near.Inside)
                + ", matches " + near.Fences.Count + "\n");
            foreach (var f in near.Fences)
                Console.Write("  fence " + f.Id + " " + f.Name + " " + f.Shape
                    + " " + F6(f.DistanceMeters) + "m\n");
            var far = service.Check(n500.Lat, n500.Lng, "shop-1");
            Console.Write("check 500m north: inside " + Bool(far.Inside)
                + ", matches " + far.Fences.Count + "\n");
            var badCheck = service.Check(200, n50.Lng, "shop-1");
            Console.Write("check bad lat: error " + badCheck.Error + "\n");

            Console.Write("GeoFenceAI demo complete\n");
            return 0;
        }
    }
}
