using System;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace frou01.UdonSharpPickupCable.Samples
{
    /// <summary>
    /// Wireが4本（float,float,int,reference）のCable。多芯ケーブルのサンプル。
    /// </summary>
    public class SimpleMultiCable : Cable
    {
        private const int WireCount = 4;

        /// <summary>
        /// Writerがいないときの値
        /// </summary>
        public float defaultValue_0;
        public float defaultValue_1;
        public int defaultValue_2;
        public UdonSharpBehaviour defaultValue_3;

        /// <summary>
        /// Writerのときに書き込む値。
        /// </summary>
        public float valueToWrite_0;
        public float valueToWrite_1;
        public int valueToWrite_2;
        public UdonSharpBehaviour valueToWrite_3;

        /// <summary>
        /// 今のNetの疑似ポインタ。毎フレーム読むならこの参照を読む。Netが変わると差し替わる。
        /// </summary>
        [NonSerialized] public float[] pointer_0;
        [NonSerialized] public float[] pointer_1;
        [NonSerialized] public int[] pointer_2;
        [NonSerialized] public UdonSharpBehaviour[] pointer_3;

        void Start()
        {
            for (int i = 0; i < 4; i++)
            {
                // 同じNetの別のCableが先に配り直していれば、もう一度やらなくてよい
                if (currentPointers != null && currentPointers.Length > i && currentPointers[i] != null) continue;
                RequestRefresh(i);
            }
        }

        protected override void OnNetChanged(int wire, Array pointer)
        {
            switch (wire)
            {
                case 0:
                    if (valueToWrite_0 != defaultValue_0) ((float[])pointer)[0] = valueToWrite_0;
                    this.pointer_0 = (float[])pointer;
                    break;
                case 1:
                    if (valueToWrite_1 != defaultValue_1) ((float[])pointer)[0] = valueToWrite_1;
                    this.pointer_1 = (float[])pointer;
                    break;
                case 2:
                    if (valueToWrite_2 != defaultValue_2) ((int[])pointer)[0] = valueToWrite_2;
                    this.pointer_2 = (int[])pointer;
                    break;
                case 3:
                    if (valueToWrite_3 != defaultValue_3) ((UdonSharpBehaviour[])pointer)[0] = valueToWrite_3;
                    this.pointer_3 = (UdonSharpBehaviour[])pointer;
                    break;
            }
        }

        protected override void ResetToDefault(int wire, Array pointer)
        {
            switch (wire)
            {
                case 0:
                    ((float[])pointer)[0] = defaultValue_0;
                    break;
                case 1:
                    ((float[])pointer)[0] = defaultValue_1;
                    break;
                case 2:
                    ((int[])pointer)[0] = defaultValue_2;
                    break;
                case 3:
                    ((UdonSharpBehaviour[])pointer)[0] = defaultValue_3;
                    break;
            }
        }

        protected override object[] CreateSourcePointers()
        {
            object[] sourcePointers = new object[WireCount];
            sourcePointers[0] = new float[1];
            sourcePointers[1] = new float[1];
            sourcePointers[2] = new int[1];
            sourcePointers[3] = new UdonSharpBehaviour[1];
            return sourcePointers;
        }
    }
}