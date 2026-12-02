using Instant2D.Collision.Shapes;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Instant2D.Collision.Shapes;

public partial interface ICollisionShape {
    /// <summary>
    /// Contains intersection checks of AABB against different shapes.
    /// </summary>
    public static class Polygons {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void ProjectAxis(Vector2 axis, ReadOnlySpan<Vector2> shape, ref float min, ref float max) {
            min = max = Vector2.Dot(shape[0], axis);
            for (var i = 1; i < shape.Length; i++) {
                // To project a point on an axis use the dot product
                var proj = Vector2.Dot(shape[i], axis);
                if (proj < min) min = proj;
                if (proj > max) max = proj;
            }
        }

        /// <summary>
        /// Calculates polygon-to-polygon intersection using Separating Axis Theorem (SAT) with pre-cached Polygon information.
        /// </summary>
        /// <param name="a"> First polygon. </param>
        /// <param name="b"> Second polygon. </param>
        /// <param name="penetrationVector"> Penetration vecetor of intersection. </param>
        /// <param name="normal"> Normal vector of intersection. </param>
        /// <returns> Whether or not intersection occured. </returns>
        public static bool ToPolygon(Polygon a, Polygon b, out Vector2 penetrationVector, out Vector2 normal) {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            static float IntervalDistance(float minA, float maxA, float minB, float maxB) => minA < minB ? minB - maxA : minA - maxB;

            penetrationVector = Vector2.Zero;
            normal = Vector2.Zero;

            var firstEdges = a.EdgeNormals;
            var secondEdges = b.EdgeNormals;
            var minIntervalDistance = float.PositiveInfinity;
            var translationAxis = new Vector2();
            var polygonOffset = a.Position - b.Position;

            for (var edgeIndex = 0; edgeIndex < firstEdges.Length + secondEdges.Length; edgeIndex++) {
                // 1. Find if the polygons are currently intersecting
                // Polygons have the normalized axis perpendicular to the current edge cached for us
                var axis = edgeIndex < firstEdges.Length ? firstEdges[edgeIndex] : secondEdges[edgeIndex - firstEdges.Length];

                // Find the projection of the polygon on the current axis
                float minA = 0, minB = 0, maxA = 0, maxB = 0;
                ProjectAxis(axis, a._vertices, ref minA, ref maxA);
                ProjectAxis(axis, b._vertices, ref minB, ref maxB);

                // get our interval to be space of the second Polygon. Offset by the difference in position projected on the axis.
                Vector2.Dot(ref polygonOffset, ref axis, out float relativeIntervalOffset);
                minA += relativeIntervalOffset;
                maxA += relativeIntervalOffset;

                // check if the polygon projections are currentlty intersecting
                float intervalDist = IntervalDistance(minA, maxA, minB, maxB);

                // If the polygons are not intersecting and won't intersect, exit the loop
                if (intervalDist > 0) {
                    return false;
                }

                // Check if the current interval distance is the minimum one. If so store the interval distance and the current distance.
                // This will be used to calculate the minimum translation vector
                intervalDist = Math.Abs(intervalDist);
                if (intervalDist < minIntervalDistance) {
                    minIntervalDistance = intervalDist;
                    translationAxis = axis;

                    if (Vector2.Dot(translationAxis, polygonOffset) < 0)
                        translationAxis = -translationAxis;
                }
            }

            penetrationVector = -translationAxis * minIntervalDistance;
            normal = translationAxis;

            return true;
        }
    }
}
