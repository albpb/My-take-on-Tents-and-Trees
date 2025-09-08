using Assets.Scripts;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting.Antlr3.Runtime.Tree;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class GameScript : MonoBehaviour
{
    // SIGNLETON
    public static GameScript Instance { get; private set; }

    // board
    private Cell[,] _board;

    private int[] _tentsRows;
    private int[] _tentsCols;

    private Stack<PolloLoco> _treesTemporal;
    private int _remainingTents;

    // logic

    private bool grassing = false;
    private bool erasing = false;
    private bool blocked = false;
    private bool won = false;


    private int[] userTentsRows;
    private int[] userTentsCols;

    private int newSize = -1;
    private int newTrees = -1;

    private bool customSeed;

    // seed

    private int _seed;

    // Tiles (as array): 0-> normal 1-> grass 2-> tree 3-> tent

    public TileBase[] CellSprites;
    public TileBase[] NumbersSprites;
    public TileBase[] ErrorSprites;
    public TileBase[] DoneSprites;

    /*
    public Texture2D CellGrassSprite;
    public Texture2D CellTreeSprite;
    public Texture2D CellTentSprite;
    */
    // Params

    public Tilemap TentsMap;

    [SerializeField] private GameObject _text;

    [SerializeField] private GameObject _ngpWindow;

    public int _size;

    public int _trees;

    // NG+ inputs
    public TMP_InputField sizeInput;
    public TMP_InputField treeInput;
    public TMP_InputField seedInput;



    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        sizeInput.onValueChanged.AddListener(changeDimension);
        treeInput.onValueChanged.AddListener(changeTree);
        seedInput.onValueChanged.AddListener(changeSeed);

        _ngpWindow.SetActive(false);
    }


    void Start()
    {
        customSeed = false;
        
        /* Creamos tablero
        * etc etc
        */
        NewBoard();
        printBoard();

        adjustCamera();

    }



    void NewBoard()
    {
        if (newTrees != -1) _trees = newTrees;
        if (newSize != -1)
        {
            _size = newSize;

            adjustCamera();
        }

        _remainingTents = _trees;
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


        userTentsCols = new int[_size];
        userTentsRows = new int[_size];

        _treesTemporal = new Stack<PolloLoco>();

        if (!customSeed)
        {
            _seed = DateTime.Now.Millisecond + DateTime.Now.Second * 1000;
        }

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
                                i--;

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
                    (int, int)[] directions = Utilities.getShuffledDirections(ref rnd);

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
        printNumbers();

    }
    void solvePrint()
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
        
        printNumbers(1);

    }
    void printNumbers(int mode = 0)
    {
        TileBase[] tb;
        if (mode == 0) tb = NumbersSprites;
        else tb = DoneSprites;

            for (int i = 0; i < _size; i++)
            {
                if (_tentsCols[i] > 9)
                {
                    TentsMap.SetTile(new Vector3Int(_size, i), tb[10]);
                }
                else
                {
                    TentsMap.SetTile(new Vector3Int(_size, i), tb[_tentsCols[i]]);
                }
                if (_tentsRows[i] > 9)
                {
                    TentsMap.SetTile(new Vector3Int(i, _size), tb[10]);
                }
                else
                {
                    TentsMap.SetTile(new Vector3Int(i, _size), tb[_tentsRows[i]]);
                }
            }

    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            newGame();
        }
        else if (Input.GetKeyDown(KeyCode.S))
        {
            blocked = true;
            solvePrint();
        }

        // Poner hierba
        else if (Input.GetMouseButtonDown(1) && !blocked)
        {
            Vector3Int vector = getCell();
            if (validPositionCell(vector) && !_board[vector.x, vector.y].tree)
            {
                if (_board[vector.x, vector.y].grassed)
                {
                    TentsMap.SetTile(vector, CellSprites[0]);
                    _board[vector.x, vector.y].grassed = false;
                    
                    erasing = true;

                    checkZeroLine(vector);
                }
                else if (!_board[vector.x, vector.y].grassed && !_board[vector.x, vector.y].tented)
                {
                    TentsMap.SetTile(vector, CellSprites[1]);
                    _board[vector.x, vector.y].grassed = true;
                    
                    grassing = true;

                    checkZeroLine(vector);
                }
            }
        }
        else if (Input.GetMouseButton(1) && !blocked)
        {
            Vector3Int vector = getCell();
            if (validPositionCell(vector) && !_board[vector.x, vector.y].tree)
            {
                if (!_board[vector.x, vector.y].grassed && grassing)
                {
                    TentsMap.SetTile(vector, CellSprites[1]);
                    _board[vector.x, vector.y].grassed = true;
                    _board[vector.x, vector.y].tented = false;

                    grassing = true;

                    checkZeroLine(vector);
                }
                else if (_board[vector.x, vector.y].grassed && erasing)
                {
                    TentsMap.SetTile(vector, CellSprites[0]);
                    _board[vector.x, vector.y].grassed = false;

                    checkZeroLine(vector);
                }
            }
        }
        else if (Input.GetMouseButtonUp(1) && !blocked)
        {
           grassing = false;
           erasing = false;   
        }
        else if (Input.GetMouseButtonDown(0) && !blocked)
        {
            Vector3Int vector = getCell();
            if (validPositionCell(vector) && !_board[vector.x, vector.y].tree)
            {
                if (_board[vector.x, vector.y].tented)
                {
                    TentsMap.SetTile(vector, CellSprites[0]);
                    _board[vector.x, vector.y].tented = false;


                    _board[vector.x, vector.y].error = false;

                    // Check Row/Cols Errors

                    userTentsRows[vector.x]--;
                    userTentsCols[vector.y]--;

                    decideRowColor(vector);


                    // Now we check tents that were close
                    int[] i_directions = { -1, -1, -1, 0, 0, 1, 1, 1 };
                    int[] j_directions = { -1, 0, 1, -1, 1, -1, 0, 1 };

                    for (int i = 0; i < i_directions.Length; i++)
                    {
                        if (i_directions[i] + vector.x < _size && i_directions[i] + vector.x >= 0 &&
                            j_directions[i] + vector.y < _size && j_directions[i] + vector.y >= 0 &&
                            _board[i_directions[i] + vector.x, j_directions[i] + vector.y].tented)
                        {
                            bool[,] vis = new bool[_size, _size];
                            checkTentErrorAdd(new Vector3Int(i_directions[i] + vector.x, j_directions[i] + vector.y), ref vis);
                        }
                    }

                }
                else
                {
                    _board[vector.x, vector.y].tented = true;
                    _board[vector.x, vector.y].grassed = false;

                    // Check Row/Cols Errors
                    userTentsRows[vector.x]++;
                    userTentsCols[vector.y]++;

                    decideRowColor(vector);

                    bool[,] vis = new bool[_size, _size];
                    checkTentErrorAdd(vector, ref vis);



                }
            }
        }
        checkWin();
    }
    private void adjustCamera()
    {

        Camera.main.transform.position = new Vector3(_size, _size / 2f, -1f);

        // Quiero que más o menos la escala sea similar a 8 -> 6f, entonces:
        Camera.main.orthographicSize = (_size * 6f) / 8f;
    }


    // Here we decide Tent Color!
    // We check if there's a Tent close -> true
    // We check if there's a Tree close -> false
    // We will use an DFS type algorithm
    private void checkTentErrorAdd(Vector3Int vector, ref bool[,] vis)
    {
        if (vis[vector.x, vector.y]) return;

        vis[vector.x, vector.y] = true;
        // Set
        int[] i_directions = { -1, -1, -1, 0, 0, 1, 1, 1 };
        int[] j_directions = { -1, 0, 1, -1, 1, -1, 0, 1 };

        bool isTreeClose = false;
        bool isTentClose = false;
        for (int i = 0; i < i_directions.Length; i++)
        {
            if (i_directions[i] + vector.x < _size && i_directions[i] + vector.x >= 0 &&
                j_directions[i] + vector.y < _size && j_directions[i] + vector.y >= 0)
            {
                if (_board[i_directions[i] + vector.x, j_directions[i] + vector.y].tree 
                    && (i_directions[i] == 0 ||j_directions[i] == 0)) isTreeClose = true;
                

                if (_board[i_directions[i] + vector.x, j_directions[i] + vector.y].tented)
                {
                    isTentClose = true;

                    checkTentErrorAdd(new Vector3Int(i_directions[i] + vector.x, j_directions[i] + vector.y), ref vis);
                }
            }
        }
        if (!isTreeClose || isTentClose)
        {
            _board[vector.x, vector.y].error = true;
            TentsMap.SetTile(vector, CellSprites[4]);
        }
        else
        {
            _board[vector.x, vector.y].error = false;
            TentsMap.SetTile(vector, CellSprites[3]);
        }
    }

    private void decideRowColor(Vector3Int vector)
    {
        TileBase[] numberColors;

        // Rows:
        if (userTentsRows[vector.x] > _tentsRows[vector.x])
            numberColors = ErrorSprites;
        else if (userTentsRows[vector.x] == _tentsRows[vector.x] && userTentsRows[vector.x] != 0)
            numberColors = DoneSprites;
        else
            numberColors = NumbersSprites;

        if (_tentsRows[vector.x] > 9)
            TentsMap.SetTile(new Vector3Int(vector.x, _size), numberColors[10]);
        else
            TentsMap.SetTile(new Vector3Int(vector.x, _size), numberColors[_tentsRows[vector.x]]);

        // Columns:
        if (userTentsCols[vector.y] > _tentsCols[vector.y])
            numberColors = ErrorSprites;
        else if (userTentsCols[vector.y] == _tentsCols[vector.y] && userTentsCols[vector.y] != 0)
            numberColors = DoneSprites;
        else
            numberColors = NumbersSprites;

        if (_tentsCols[vector.y] > 9)
            TentsMap.SetTile(new Vector3Int(_size, vector.y), numberColors[10]);
        else
            TentsMap.SetTile(new Vector3Int(_size, vector.y), numberColors[_tentsCols[vector.y]]);

    }
    private void checkZeroLine(Vector3Int vector)
    {
        bool notgrassedFound = false;
        if (_tentsRows[vector.x] == 0)
        {
            for (int i = 0; i < _size && !notgrassedFound; i++)
            {
                if (!_board[vector.x, i].grassed && !_board[vector.x, i].tree) notgrassedFound = true;
            }

            if (notgrassedFound)
                TentsMap.SetTile(new Vector3Int(vector.x, _size), NumbersSprites[0]);
            else
                TentsMap.SetTile(new Vector3Int(vector.x, _size), DoneSprites[0]);

        }

        notgrassedFound = false;
        if (_tentsCols[vector.y] == 0)
        {
            for (int i = 0; i < _size && !notgrassedFound; i++)
            {
                if (!_board[i, vector.y].grassed && !_board[i, vector.y].tree) notgrassedFound = true;
            }
            if (notgrassedFound)
                TentsMap.SetTile(new Vector3Int(_size, vector.y), NumbersSprites[0]);
            else
                TentsMap.SetTile(new Vector3Int(_size, vector.y), DoneSprites[0]);

        }



    }
    private void checkWin()
    {
        // Check if theres a wrong tent
        // and if rows/cols are cleared!
        for (int i = 0; i < _size; i++)
        {
            // error in tents?
            for (int j = 0; j < _size; j++)
            {
                if (_board[i, j].error) return;
            }
            // rows cols are cleared?
            if (_tentsCols[i] != userTentsCols[i]) return;
            if (_tentsRows[i] != userTentsRows[i]) return;

        }
        // you won!
        Win();

    }
    private void Win()
    {
        if (!won)
        {
            _ngpWindow.SetActive(true);
            LeanTween.cancel(_ngpWindow);
            LeanTween.scale(_ngpWindow, new Vector3(1f, 1f), 1f).setEaseOutExpo();

            won = true;
        }


        blocked = true;

        _text.SetActive(true); 
        LeanTween.cancel(_text);
        LeanTween.scale(_text, new Vector3(0.75f, 0.75f), 1f).setEaseOutExpo();

    }

    public void newGame()
    {
        LeanTween.cancel(_text);
        LeanTween.scale(_text, new Vector3(0.5f, 0.5f), 1f).setEaseOutExpo();
        _text.SetActive(false);
        NewBoard();
        printBoard();
        blocked = false;
    }

    private Vector3Int getCell()
    {
        Vector3 worldPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        return TentsMap.WorldToCell(worldPosition);
    }

    private bool validPositionCell(Vector3Int vector)
    {
        if (vector.x < 0 || vector.x >= _size) return false;
        if (vector.y < 0 || vector.y >= _size) return false;
        return true;
    }


    // instance functions:

    public int getSeed()
    {
        return _seed;
    }

    // new game plus options:

    public void changeDimension(string str)
    {
        int n;
        Int32.TryParse(str, out n);

        if (n > 3 && n < 30)
        {
            newSize = n;

            if (_trees >= (n / 2) * (n / 2) || _trees < 0
                || newTrees >= (n/2) * (n/2))
            {
                newTrees = 1;
            }
        }
    }

    public void changeTree(string str)
    {
        int n;
        Int32.TryParse(str, out n);

        if (n >= (_size/2)* (_size / 2) || n < 0)
        {
            newTrees = 1;
        }
        else
        {
            newTrees = n;
        }
    }


    public void changeSeed(string str)
    {
        if (str != "")
        {
            int n;
            Int32.TryParse(str, out n);

            _seed = n;
            customSeed = true;

        }
    }
}
