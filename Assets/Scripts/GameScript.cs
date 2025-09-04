using Assets.Scripts;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GameScript : MonoBehaviour
{
    // board
    private Cell[,] _board;

    private int[] _tentsRows;
    private int[] _tentsCols;

    private Stack<PolloLoco> _treesTemporal;

    // seed

    private int _seed;

    // Tiles (as array): 0-> normal 1-> grass 2-> tree 3-> tent

    public TileBase[] CellSprites;

    /*
    public Texture2D CellGrassSprite;
    public Texture2D CellTreeSprite;
    public Texture2D CellTentSprite;
    */
    // Params

    public Tilemap TentsMap;


    public int _size;

    public int _trees;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        /* Creamos tablero
        * etc etc
        */
        NewBoard();
        printBoard();


        Camera.main.transform.position = new Vector3(_size / 2f, _size / 2f, -1f);
        Camera.main.orthographicSize = 6f;

    }



    void NewBoard()
    {
        _board = new Cell[_size,_size];

        for (int i = 0; i < _size; i++)
        {
            for (int j = 0; j < _size; j++)
            {
                _board[i,j] = new Cell();
            }
        }

        _tentsRows = new int[_size];
        _tentsCols = new int[_size];

        _treesTemporal = new Stack<PolloLoco>();

        _seed = DateTime.Now.Millisecond + DateTime.Now.Second * 1000;

        System.Random rnd = new System.Random(_seed);

        for (int i = 0; i < _trees; i++)
        {
            int random_i, random_j;
            int tent_i = 0, tent_j = 0;
            bool found = false;
            bool roundCompleted = false;
            bool isNotValid = false;


            random_i = rnd.Next(_size);
            random_j = rnd.Next(_size);

            while (!found)
            {

                isNotValid = _board[random_i, random_j].tree || isNotValid;

                if (isNotValid)
                {
                    random_j++;
                    if (random_j >= _size)
                    {
                        random_j = 0;
                        random_i++;

                        if (random_i >= _size)
                        {
                            random_i = 0;

                            if (roundCompleted)
                            {
                                PolloLoco lastTree = _treesTemporal.Last();
                                _treesTemporal.Pop();

                                Debug.Log(lastTree.tent_i + " " + lastTree.tent_j);
                                Debug.Log(_treesTemporal);

                                backTrack(lastTree.tree_i, lastTree.tree_j, lastTree.tent_i, lastTree.tent_j);

                                roundCompleted = false;
                            }
                            else
                            {
                                roundCompleted = true;
                            }

                        }
                    }
                    isNotValid = false;
                }
                else
                {
                    _board[random_i, random_j].tree = true;
                    (int, int)[] directions = Utilities.getShuffledDirections(_seed);

                    for (int j = 0; j < directions.Length && !found; j++)
                    {

                        tent_i = directions[j].Item1 + random_i;
                        tent_j = directions[j].Item2 + random_j;
                        

                        if (tent_i < _size && tent_i >= 0 &&
                        tent_j < _size && tent_j >= 0)
                        {

                            found = validateTentAndSetIfSo(directions[j].Item1 + random_i, directions[j].Item2 + random_j);
                        }
                    }
                    // Backtracking huele bicho
                    if (!found)
                    {
                        _board[random_i, random_j].tree = false;
                        isNotValid = true;
                    }
                    else
                    {
                        PolloLoco temporal = new PolloLoco
                        {
                            tree_i = random_i,
                            tree_j = random_j,
                            tent_i = tent_i,
                            tent_j = tent_j
                        };

                        _treesTemporal.Push(temporal);
                    }
                }

            }

            _tentsRows[tent_i]++;
            _tentsCols[tent_j]++;
        }


    }



    bool validateTentAndSetIfSo(int random_i, int random_j)
    {
        // Validate
        if (!_board[random_i, random_j].IsFreePushTent()) return false;

        int[] i_directions = { -1, -1, -1, 0, 0, 1, 1, 1 };
        int[] j_directions = { -1, 0, 1, -1, 1, -1, 0, 1};


        /*
        for (int i = 0; i < i_directions.Length; i++)
        {
            if (i_directions[i] + random_i < _size && i_directions[i] + random_i >= 0 &&
                j_directions[i] + random_j < _size && j_directions[i] + random_j >= 0)
            {
            //    if (!_board[i_directions[i] + random_i, j_directions[i] + random_j].IsAreaFree()) return false;
            }
        }*/

        setTent(random_i, random_j);
        return true;
    }
    void setTent(int random_i, int random_j)
    {
        // Set
        int[] i_directions = { -1, -1, -1, 0, 0, 1, 1, 1 };
        int[] j_directions = { -1, 0, 1, -1, 1, -1, 0, 1 };

        _board[random_i, random_j].theory_tent = true;
        
        for (int i = 0; i < i_directions.Length; i++)
        {
            if (i_directions[i] + random_i < _size && i_directions[i] + random_i >= 0 &&
                j_directions[i] + random_j < _size && j_directions[i] + random_j >= 0)
            {
                _board[i_directions[i] + random_i, j_directions[i] + random_j].touched = true;
            }
        }
    }
    
    void backTrack(int tree_i, int tree_j, int tent_i, int tent_j)
    {
        _board[tree_i, tree_j].tree = false;
        _board[tent_i, tent_j].theory_tent = false;


        // Set
        int[] i_directions = { -1, -1, -1, 0, 0, 1, 1, 1 };
        int[] j_directions = { -1, 0, 1, -1, 1, -1, 0, 1 };


        for (int i = 0; i < i_directions.Length; i++)
        {
            if (i_directions[i] + tree_i < _size && i_directions[i] + tree_i >= 0 &&
                j_directions[i] + tree_j < _size && j_directions[i] + tree_j >= 0)
            {
                _board[i_directions[i] + tree_i, j_directions[i] + tree_j].touched = false;
            }
        }

    }
    void printBoard()
    {
        TentsMap.ClearAllTiles();
        for (int i = 0; i < _size; i++)
        {
            for (int j = 0; j < _size; j++)
            {
                if (_board[i, j].tree)
                {
                    TentsMap.SetTile(new Vector3Int(i, j), CellSprites[2]);
                }
                else
                {
                    TentsMap.SetTile(new Vector3Int(i, j), CellSprites[0]);
                }
            }
        }
    }
    void solve()
    {
        TentsMap.ClearAllTiles();
        for (int i = 0; i < _size; i++)
        {
            for (int j = 0; j < _size; j++)
            {
                if (_board[i, j].tree)
                {
                    TentsMap.SetTile(new Vector3Int(i, j), CellSprites[2]);
                }
                else if (_board[i, j].theory_tent)
                {
                    TentsMap.SetTile(new Vector3Int(i, j), CellSprites[3]);
                }
                else
                {
                    TentsMap.SetTile(new Vector3Int(i, j), CellSprites[1]);
                }
            }
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            NewBoard();
            printBoard();
        }
        else if (Input.GetKeyDown(KeyCode.S))
        {
            solve();
        }

    }
}
