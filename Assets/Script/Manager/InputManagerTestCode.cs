//using UnityEngine;

//public class InputManagerTestCode : MonoBehaviour
//{
//    // move: 장풍(2-3-6), buffer: [..., 2, 2, 3, 6, 6]
//    public bool CheckCommand(MoveData move, List<InputRecord> buffer)
//    {
//        // [포인터 1] 커맨드 포인터: "지금 장풍의 '6'을 찾을 차례야" (인덱스 2)
//        int commandIdx = move.steps.Count - 1;

//        // [포인터 2] 버퍼 포인터: "입력 버퍼의 맨 끝(최신)부터 볼게"
//        int bufferIdx = buffer.Count - 1;

//        // 단계(Step)를 다 찾을 때까지 계속 과거로 거슬러 올라갑니다.
//        while (commandIdx >= 0)
//        {
//            var currentStep = move.steps[commandIdx]; // 예: "6번 방향을 찾아라"
//            bool stepFound = false;

//            // [핵심] 여기서부터 '과거 탐색' 시작!
//            // searchLimit: "지금부터 딱 10프레임 전까지만 뒤져볼 거야"
//            int searchLimit = bufferIdx - currentStep.frameWindow;
//            if (searchLimit < -1) searchLimit = -1;

//            // 버퍼 포인터 위치부터 과거(왼쪽)로 한 칸씩 이동하며 검사
//            for (int i = bufferIdx; i > searchLimit; i--)
//            {
//                if (buffer[i].direction == currentStep.direction)
//                {
//                    // "오! 6번 방향 찾았다!"
//                    stepFound = true;

//                    // [매우 중요] 
//                    // 다음 찾을 방향(3번)은 지금 찾은 '6'보다 더 과거에 있어야 하므로,
//                    // 버퍼 포인터를 찾은 위치(i)보다 한 칸 더 과거(i - 1)로 점프시킵니다.
//                    bufferIdx = i - 1;

//                    // 다음 찾을 단계(6 -> 3)로 넘어갑니다.
//                    commandIdx--;
//                    break;
//                }
//            }

//            // 만약 10프레임을 다 뒤졌는데도 '6'이 없으면? "장풍 아님!" 하고 바로 종료.
//            if (!stepFound) return false;
//        }

//        // while문을 무사히 빠져나왔다면 2, 3, 6을 모두 순서대로(역순으로) 찾았다는 뜻!
//        return true;
//    }
//}
