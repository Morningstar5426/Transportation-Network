using Microsoft.VisualBasic;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Intrinsics.Arm;

namespace Transport
{
    public partial class TransportationNetwork
    {
        // Sentinel value representing no edge between two vertices.
        public const uint NO_ROAD = Int32.MaxValue;

        private string[]? suburbs; //an array storing the names of those suburbs in the city
        private uint[,]? distances; //an adjecency matrix storing distances between the suburbs. If there is a road linking two suburbs, the distance is Int32.MaxValue.

        public string[]? Suburbs
        {
            get { return suburbs; }
        }

        public uint[,]? Distances
        {
            get { return distances; }
        }

        //Load information about a transportation network from a text file, filePath, and put into the information into this transportation network.
        //Preconditions: the given file exists at the given path and the file is not empty.
        //Postconditions: return true, if the information about the transportation network has been loaded successfully (the suburbs are stored in the class field, suburbs, in ascending order by suburb name and the road distances between the suburbs are stored in the class fields, distances;
        //                otherwise, return false and both suburbs and distances are null.
        public bool LoadTransportationNetwork(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return false;
            }

            List<string[]> roads = new List<string[]>();
            HashSet<string> suburbsSet = new HashSet<string>();

            using (StreamReader sr = new StreamReader(filePath))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    string[] strings = line.Split(',');
                    if (strings.Length != 3)
                    {
                        return false;
                    }
                    string n1 = strings[0].Trim();
                    string n2 = strings[1].Trim();
                    string n3 = strings[2].Trim();

                    if (string.IsNullOrEmpty(n1) || string.IsNullOrEmpty(n2))
                    {
                        return false;
                    }
                    if (!int.TryParse(n3, out int distance) || distance == 0)
                    {
                        return false;
                    }
                    roads.Add(new string[] { n1, n2, n3 });
                    suburbsSet.Add(n1);
                    suburbsSet.Add(n2);
                }
                    


            }
            suburbs = new List<string>(suburbsSet).ToArray();
            Array.Sort(suburbs);
            int n = suburbs.Length;
            distances = new uint[n, n];

            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    if (i == j)
                    {
                        distances[i,j] = 0;
                    }
                    else
                    {
                        distances[i, j] = NO_ROAD;
                    }
                }

            foreach (string[] road in roads)
            {
                int i = Array.IndexOf(suburbs, road[0]);
                int j = Array.IndexOf(suburbs, road[1]);
                uint k = uint.Parse(road[2]);

                distances[i, j] = k;
                distances[j, i] = k;
            }

            return true;

        }


        //Save information about the transportation network to a text file, filePath  
        //Preconditions: a transportation network has been loaded and is valid.
        //Postconditions: return true, if the information about this transportation network has been successfully saved to the given text file;
        //                otherwise, return false. This transportation network remains unchanged.    
        public bool SaveTransportationNetwork(string filePath)
        {
            if (suburbs == null || suburbs.Length == 0 || distances == null || string.IsNullOrWhiteSpace(filePath))
            {
                return false;
            }

            using (StreamWriter sw = new StreamWriter(filePath))
            {
                int n = suburbs.Length;
                for (int i = 0; i < n; i++)
                {
                    for (int j = i+1; j < n; j++)
                    {
                        if (distances[i, j] != int.MaxValue)
                        {
                            sw.WriteLine($"{suburbs[i]},{suburbs[j]},{distances[i, j]}");
                        }
                    }
                }
            }
            return true;
        }

        //Add a new road between suburb 1 and suburb 2 to the transportation network   
        //Preconditions: there is no road between suburb1 and suburb2, both suburb1 and suburb2 are valid (in suburbs), distance > 0, suburb1 != suburb2, and currently there is no road between suburb1 and suburb2. 
        //Postconditions: return true, if the new road has been added into this transportation network; otherwise, 
        //                return false, if the road is not new or suburb1 or suburb2 is not in the transportation network, and this transportation network remains unchanged. 
        public bool AddRoad(string suburb1, string suburb2, uint distance)
        {
            if (suburbs == null || distances == null || distance == 0 || suburb1 == suburb2)
            {
                return false;
            }

            int index1 = Array.IndexOf(suburbs, suburb1);
            int index2 = Array.IndexOf(suburbs, suburb2);

            if (index1 < 0 || index2 < 0)
            {
                return false;
            }

            if (distances[index1, index2] != int.MaxValue)
            {
                return false;  
            }

            distances[index1, index2] = distance;
            distances[index2, index1] = distance;
            return true;
        }

        //Remove an existing road from the transportation network   
        //Preconditions: both suburb1 and suburb2 are connected by at least two roads
        //Postconditions: return true, the road (suburb1, suburb2) has been removed from the transportation network if the road exists; 
        //                otherwise, return false, the transportation network remains unchanged.    
        public bool RemoveRoad(string suburb1, string suburb2)
        {
            if (suburbs == null || distances == null)
            {
                return false;
            }

            int index1 = Array.IndexOf(suburbs, suburb1);
            int index2 = Array.IndexOf(suburbs, suburb2);

            if (index1 < 0 || index2 < 0)
            {
                return false;
            }

            if (distances[index1, index2] == int.MaxValue)
            {
                return false;
            }

            int connection1 = 0;
            int connection2 = 0;
            for (int i = 0; i < suburbs.Length; i++)
            {
                if (i != index2 && distances[index1, i] != uint.MaxValue)
                {
                    connection1++;
                }
                if (i != index1 && distances[index2, i] != uint.MaxValue)
                {
                    connection2++;
                }

            }

            if (connection1 < 1 || connection2 < 1)
            {
                return false;
            }


            distances[index1, index2] = int.MaxValue;
            distances[index2, index1] = int.MaxValue;
            return true;
        }

        //Check if this transportation network is connected. A transportation network is connected, if there is a path from any suburb to all other suburbs in this transportation network. 
        //Preconditions: transportation network information has been loaded into the system.
        //Postconditions: return true, if this transportation network is connected; otherwise, return false. This transportation network remains unchanged.
        public bool IsConnected()
        {
            if (suburbs == null || distances == null || suburbs.Length == 0)
            {
                return false;
            }

            int n = suburbs.Length;
            bool[] visited = new bool[n];
            Queue<int> q = new Queue<int>();

            q.Enqueue(0);
            visited[0] = true;

            while (q.Count > 0)
            {
                int curr = q.Dequeue();

                for (int i = 0; i < n; i++)
                {
                    if (!visited[i] && distances[curr, i] != NO_ROAD)
                    {
                        visited[i] = true;
                        q.Enqueue(i);
                    }
                }
            }
            return visited.All(v => v);

        }

        // Searches for the shortest path between startSuburb and endSuburb. The total distance between these two suburbs is saved in the "distance" output variable.
        // Preconditions: startSuburb and endSuburb are in the suburbs list, and startSuburb != endSuburb.
        // Postconditions: return true and a shortest path via the out parameter *path*, and the shortest distance via the out parameter *distance* if there exists a path between startSuburb and endSuburb; otherwise, return false, path = null, and distance = Int32.MaxValue.
        public bool FindShortestPath(string startSuburb, string endSuburb, out List<string>? path, out uint distance)
        {
            path = null;
            distance = (uint)int.MaxValue;

            if (startSuburb == null || endSuburb == null || startSuburb == endSuburb)
            {
                return false;
            }

            int index1 = Array.IndexOf(suburbs, startSuburb);
            int index2 = Array.IndexOf(suburbs, endSuburb);

            if (index1 == -1 || index2 == -1)
            {
                return false;
            }

            int n = suburbs.Length;
            uint[] dist = new uint[n];
            bool[] visited = new bool[n];
            int[] previous = new int[n];

            for (int i = 0; i < n; i++)
            {
                dist[i] = int.MaxValue;
                visited[i] = false;
                previous[i] = -1;
            }
            dist[index1] = 0;

            for (int count = 0; count < n - 1; count++)
            {
                int u = -1;
                uint min = int.MaxValue;
                for (int v = 0; v < n; v++)
                {
                    if (!visited[v] && dist[v] < min)
                    {
                        min = dist[v];
                        u = v;
                    }
                }

                if (u == -1)
                {
                    break;
                }

                visited[u] = true;

                for (int v = 0; v < n; v++)
                {
                    if (!visited[v] && distances[u, v] != int.MaxValue && dist[u] != int.MaxValue)
                    {
                        uint alt = dist[u] + (uint)distances[u, v];
                        if (alt < dist[v])
                        {
                            dist[v] = alt;
                            previous[v] = u;
                        }
                    }
                }
            }

            if (dist[index2] == int.MaxValue)
            {
                return false;
            }
            
            List<string> resultPath = new List<string>();
            
            for (int at = index2; at != -1; at = previous[at])
            {
                resultPath.Insert(0, suburbs[at]);
            }

            path = resultPath;
            distance = dist[index2];
            return true;

        }

        //Find the minimum backbone transportation network (the minimum spanning tree)
        //Preconditions: transportation network information has been loaded into this transportation network and the transportation network is connected.
        //Postconditions: return an array of roads, forming a minimum spanning tree of the transportation network, if the pre-conditions are true; otherwise, return null.
        public List<Road>? IdentifyMinimumBackboneInfrastructure()
        {
            if (suburbs == null || distances == null || suburbs.Length == 0 || !IsConnected())
            {
                return null;
            }

            int n = suburbs.Length;
            bool[] visited = new bool[n];
            List<Road> mst = new List<Road>();
            PriorityQueue<(int, int, uint), uint> pq = new();
            visited[0] = true;

            for (int j = 0; j < n; j++)
            {
                if (distances[0, j] != NO_ROAD)
                {
                    pq.Enqueue((0, j, distances[0, j]), distances[0, j]);
                }
            }

            while (mst.Count < n - 1 && pq.Count > 0)
            {
                (int u, int v, uint weight) = pq.Dequeue();
                if (visited[v])
                {
                    continue;
                }

                visited[v] = true;
                mst.Add(new Road(suburbs[u], suburbs[v], weight));

                for (int j = 0; j < n; j++)
                {
                    if (!visited[j] && distances[v, j] != NO_ROAD)
                    {
                        pq.Enqueue((v, j, distances[v, j]), distances[v, j]);
                    }
                }
            }

            if (mst.Count == n - 1)
            {
                return mst;
            }

            else
            {
                return null;
            }
        }
    }
}