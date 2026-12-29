// Fonctions propres à l'iPhone : retour haptique et état de chauffe.
#import <UIKit/UIKit.h>
#import <Foundation/Foundation.h>

extern "C" {
    void MotelVibrer(int force) {
        static UIImpactFeedbackGenerator *leger = nil, *moyen = nil;
        dispatch_async(dispatch_get_main_queue(), ^{
            if (!leger) { leger = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight]; moyen = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium]; }
            UIImpactFeedbackGenerator *g = force > 1 ? moyen : leger; [g impactOccurred]; [g prepare];
        });
    }
    // 0 normal, 1 tiède, 2 chaud, 3 critique
    int MotelChauffe(void) { return (int)[[NSProcessInfo processInfo] thermalState]; }
}
